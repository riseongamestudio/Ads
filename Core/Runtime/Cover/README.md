# Covers

Integration Dev see [RiseOn Ads ](../../README.md) for general installation and configuration.

Two plain color layers drawn by the platform, over everything Unity draws: black `FullScreenCover` , like the full-screen ad background of networks, covers the screen and **stops the game**; `HalfScreenCover` works as a background under a half-screen ad while the ad chain changes ads, face color according to the device's light or dark theme ( `#FFFFFF` / `#29292B` , correct collapsible panel color), **doesn't** stop anything. Colors are chosen by the platform, with no parameters or settings. Both `internal` , used only by the advertising dispatcher. Any function can be called from any thread.

## Contents

- [API](#api)
- [Pause and terminal callbacks](#pause-and-terminal-callbacks)
- [Class order](#class-order)
- [Android](#android)
- [iOS](#ios)
- [Editor](#editor)
- [Haven't checked on the device yet](#havent-checked-on-the-device-yet)

## API

| Method | Behavior |
|---|---|
| `FullScreenCover.Show()` | Cover the whole screen, stop the game. When calling back while covering, keep pause, do not add a second layer |
| `FullScreenCover.Hide()` | Remove the cover and let the game resume |
| `HalfScreenCover.Prepare(panelHeight)` | Add **hidden**, its right place in the class scale, color according to the theme when called. If it already exists, repaint it according to the theme and change the height on the spot |
| `HalfScreenCover.Reveal()` / `Conceal()` | Only show/hide, never add again |
| `HalfScreenCover.Remove()` | Remove completely |

-  `panelHeight` is `PanelHeight` of the half-screen ad itself, transmitting raw: pixels on Android, points on iOS, pixels `Screen` in Editor. `≤ 0` is the whole screen. Dev must transmit ad's `PanelHeight` ; Measuring from decor view may deviate from display metrics when the device has a cutout or gesture bar.
- The half curtain only covers the panel area; The strip above belongs to the game.
- Full screen ads (for any SDK) always open **on** full screen.

## Pause and terminal callbacks

The game stops when **C# does not run on the player loop**, but `Hide()` is a C# call:

> Full veil removal is **not** scheduled through Unity's player loop.

The call can be made on any thread (JNI/DllImport post to main native, alive when Unity stops). The risk is **scheduling through the player loop**: `Update` , coroutine, `UniTask.Post` , SDK callback marshaled to the main Unity thread. The lifeline is the callback fired on the thread of the ad SDK itself (e.g. AppLovin MAX with `InvokeEventsOnUnityMainThread = false` ; on iOS it's a background `NSOperationQueue` — iOS is not exempt).

- **Every terminal show callback must call `Hide()`, including display failures.**
- Everything preceding `Hide` in that callback must not be thrown and must not touch the Unity API ( `PlayerPrefs` , `FindAnyObjectByType` , GameObject…). The condition to be checked must be calculated by the developer first on the Unity thread and then passed into bool form; previous exception `Hide` hold the curtain and pause.
- Keep the screen full until the ad behind **goes completely**: remove it and the game will run again.

## Class order

Dev integration on Android/iOS uses the native class order in the table below. The developer checks in the Editor using the column `AdsEditorLayers` to determine the canvas; The canvases share the same **Editor Sorting Order**, so the row order does not represent a different sorting order:

| Class | iOS: rank in `layer.name`  | Editor: `AdsEditorLayers` | Android |
|---|---|---|---|
| Full-screen ad | no step: controller is presented | `FullScreenAd` | Activity |
| Full-screen cover | `3000` | `FullScreenCover` | Activity |
| Ad half screen | `2000` | `HalfScreenAd` | window `TYPE_APPLICATION_SUB_PANEL` |
| The screen covers half the screen | `1000` | `HalfScreenCover` | window `TYPE_APPLICATION_SUB_PANEL` , **added first** ad |
| View without markup (e.g. banner of another SDK) | `0` | `OverGame` | |
| In-feed slot, native MRec | `-1000` | `NativeRect` | window `TYPE_APPLICATION_PANEL` |

Dev checks in Editor and sets **Editor Sorting Order** on the Ads page in the range **30000–32767**, default **30000**. All Screen Space Overlay canvases in the table, including banner, native MRec, ad, and screen, use this same number directly. Dev places the game canvas under the selected number; `AdsEditorLayers.Step` is equal to **0**, so there is no sorting order space to intersperse game UI between ad classes. Dev checks the half-screen cover according to the Editor's skin (Light or Dark).

## Android

 `RiseOnAds.androidlib` , Java package `com.riseon.ads` : `FullScreenCover` , `FullScreenCoverActivity` , `HalfScreenCover` , `BaseCover` . C# calls via `CoverPlatformAndroid` ( `AndroidJavaClass.CallStatic` ).

- **Full cover is Activity**: only the top Activity will pause the Unity system below, just like ad Activity. No line calls `UnityPlayer.pause()` .
  - Theme `RiseOnFullScreenCoverTheme` **opaque**: `Theme.Translucent` tells WindowManager that the window may not be completely covered, so the bottom Activity is kept VISIBLE and every time the window is not finished drawing, the compositor fills in with the last frame of Unity — the game is revealed through the curtain. `windowBackground` black, `windowAnimationStyle @null` .
  - **No `android:noHistory` **: the flag finishes the Activity as soon as it stops, but the Activity ad opens to stop it - the screen dies just when it's covering the connection.
  - While the curtain is rising, `Start` ignores it and does not open the second one ( `singleTop` blocks one more layer). Back was intentionally swallowed ( `onBackPressed` + callback predictive back).
- **Half curtain is window** (Dialog) `TYPE_APPLICATION_SUB_PANEL` , `Gravity.BOTTOM` , `FLAG_NOT_FOCUSABLE` , correct height `panelHeight` — **short window**, upper band is not in input region.
  - Android sorts windows by type and then by **add order**; there is no insert API. Ad half is also `SUB_PANEL` , so the shade is below the ad **only because it was added first**. `Prepare` added and then hidden in the same message (first frame drawn after both, no one sees); `Reveal` / `Conceal` set `VISIBLE` / `GONE` for decor view **directly** — not through `Dialog.show()` , because on a window that hasn't been added yet (eg Activity is dead), it will add it again, which means jumping to the top. Change high using `Window.setLayout` , updated on the spot.
  -  `Prepare` must come **before** admin's `Show` , and **on the same side** UI thread: both commands are posted to the main looper, so the correct calling order is maintained; One command runs immediately (called from the UI thread) and the other post command does not.
- Callback/C#: every main hop command equals `BaseCover.RunOnMainThread` (Handler main looper, not `Activity.runOnUiThread` — that has nothing to post when Activity is null).

## iOS

 `Native/ROAdsCover.mm` , C# calls through `CoverPlatformIOS` ( `DllImport` ). All C functions `dispatch_async` to main queue.

- Both covers are **subviews** of the Unity view, inserted in order ( `ROAdsInsertSubviewAtTier` : set `layer.name = "riseon.layer.<rank>"` , inserted right below the first subview from the bottom with a higher order, if not then `addSubview:` ). Do not use `zPosition` : UIKit hit-test in order of array `subviews` . The order of arrival does not matter.
  - Not `UIWindow` : `windowLevel` ranks absolutely above **everything**, including ads that SDK present mediation.
  - Not present: a VC can only present one thing; The curtain occupies the slot right when the SDK needs it to open the ad.
- Half curtain is a container that covers the whole host, `hitTest:` returns "not me" everywhere outside the panel; high panel `panelHeight` (point, keep odd parts — round off to ⅓pt on 3x screen). `Prepare` added with `hidden = YES` .
- **Pause**: full screen call `UnityPause(1)` and **hold** it. `UnityPause` is a flag, not a count, and all full-screen ads (all SDKs, including RiseOn's native ads) pause when opened and **resume when closed** — the resume falls while the screen is still standing. There are no reported events, so `ROAdsPauseGuard` is a `CADisplayLink` (common run-loop modes) that only lives when the curtain is full: each frame reads `UnityIsPaused()` , if it's cleared, reset it, logged once per turn. It is possible to leak **one frame** of the game running after the ad closes, behind a cloudy screen. `Hide` when there is no cover, do not touch the flag (avoid re-running the game where an ad is holding it).

## Editor

`CoverPlatformEditor` + `EditorCover` (a separate Screen Space Overlay canvas, `DontDestroyOnLoad`).

- Dev checks fake full-screen ad via `FullScreenAd` and hidden screen via `FullScreenCover` ; Both use the same **Editor Sorting Order**. Dev does not use sorting order to infer the display order between canvas ads of the same number.
- Hidden = `Canvas.enabled = false` (placeholder). Area is `Image` with `raycastTarget` even when transparent, like a window on a computer.
- The curtain doesn't stop the game. Pause in the Editor belongs to the full-screen turn: the string that starts displaying the first ad is the pack called `IEditorPauseHandler.Pause()` of `com.riseon.utils` , the last ad that closes is `IEditorPauseHandler.Resume()` (see README of the pack, section "Manager class").
- Commands from other threads are posted to the Unity thread via `SynchronizationContext` captured at `BeforeSceneLoad` ( `EditorThread` ).
- **Does not reproduce machine hazards**: Editor at time scale 0 still runs all `Update` ; a `Hide` that never arrived on the machine still arrived here.
- asmdef `RiseOn.Ads.Platforms.Editor` is `defineConstraints: ["UNITY_EDITOR"]` with `includePlatforms: []` , **not** `includePlatforms: ["Editor"]` : Unity prohibits `AddComponent` from being an editor-only MonoBehaviour.

## Haven't checked on the device yet

- Android: window `Prepare` and then hidden (decor `GONE` ) does it really not accept touch, and does it keep the right place under the ad after many turns `Reveal` / `Conceal` — read with `adb shell dumpsys window windows` .
- iOS: not yet built (Windows cannot compile Obj-C++).
