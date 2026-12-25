# Covers

For installation and setup, see [RiseOn Ads](../../README.md).

Two plain color layers drawn by the platform over everything Unity draws. The black `FullScreenCover`, like the background of networks' full-screen ads, covers the screen and **stops the game**. `HalfScreenCover` is the background under a half-screen ad while a chain swaps ads; it matches the collapsible panel color for the device's light or dark theme (`#FFFFFF` / `#29292B`) and stops **nothing**. The platform chooses the colors; there are no parameters or settings. Both are `internal`, used only by the ad code. You can call them from any thread.

## Contents

- [API](#api)
- [Rule required by the pause](#rule-required-by-the-pause)
- [Class order](#class-order)
- [Android](#android)
- [iOS](#ios)
- [Editor](#editor)
- [Not yet checked on a device](#not-yet-checked-on-a-device)

## API

| Method | Behavior |
|---|---|
| `FullScreenCover.Show()` | Covers the whole screen and stops the game. Calling it again while covering keeps the pause and adds no second layer |
| `FullScreenCover.Hide()` | Removes the cover, and the game runs again |
| `HalfScreenCover.Prepare(panelHeight)` | Adds it **hidden**, at its place in the layer order, colored by the current theme. If it already exists, repaints it and changes its height in place |
| `HalfScreenCover.Reveal()` / `Conceal()` | Only show or hide it, never add it again |
| `HalfScreenCover.Remove()` | Removes it |

- `panelHeight` is the half-screen ad's own `PanelHeight`, passed unchanged: pixels on Android, points on iOS, `Screen` pixels in the Editor. `≤ 0` means the whole screen. Pass the ad's `PanelHeight`: measuring the decor view yourself can differ from the display metrics on devices with a cutout or gesture bar.
- The half cover covers only the panel area; the strip above belongs to the game.
- Full-screen ads (of any SDK) always open **above** the full-screen cover.

## Rule required by the pause

The paused game **runs no C# on the player loop**, but `Hide()` is a C# call:

> Never schedule the removal of the full-screen cover through Unity's player loop.

You can call it from any thread (JNI/DllImport posts to the native main thread, which stays alive while Unity is stopped). What never runs is anything **scheduled** on Unity: `Update`, coroutines, `UniTask.Post`, SDK callbacks marshaled to the Unity main thread. What does run is a callback fired on the ad SDK's own thread (for example AppLovin MAX with `InvokeEventsOnUnityMainThread = false`; on iOS that is a background `NSOperationQueue`, so iOS is no exception).

- Every path that ends a show must remove the cover, including failed displays.
- Code that runs before `Hide` in that callback must not throw or touch the Unity API (`PlayerPrefs`, `FindAnyObjectByType`, GameObjects ...). Compute any condition on the Unity thread beforehand and pass it in as a bool; an exception before `Hide` leaves the cover up and the game paused.
- Keep the full-screen cover up until the ad behind it is **completely gone**: removing it resumes the game.

## Class order

On Android and iOS the layer order is native, as in the table. In the Editor the canvases come from `AdsEditorLayers` and all share the same sorting order (**Editor Previews**), so the order of the rows does not mean a difference in sorting order:

| Class | iOS: rank in `layer.name` | Editor: `AdsEditorLayers` | Android |
|---|---|---|---|
| Full-screen ad | no rank: the controller is presented | `FullScreenAd` | Activity |
| Full-screen cover | `3000` | `FullScreenCover` | Activity |
| Half-screen ad | `2000` | `HalfScreenAd` | window `TYPE_APPLICATION_SUB_PANEL` |
| Half-screen cover | `1000` | `HalfScreenCover` | window `TYPE_APPLICATION_SUB_PANEL`, **added before** the ad |
| View without a rank (e.g. another SDK's banner) | `0` | `OverGame` | |
| In-feed slot, native MRec | `-1000` | `NativeRect` | window `TYPE_APPLICATION_PANEL` |

Set **Editor Previews** (under **Sorting Order** on the Ads page) in the range **30000–30999**, default **30000**, and keep your game's canvases below it. All the Screen Space Overlay canvases in the table (banner, native MRec, ads and covers) use this number directly. `AdsEditorLayers.Step` is **0**, so there is no room to put game UI between the ad layers. The Editor's half-screen cover follows the Editor's theme (Light or Dark).

## Android

`RiseOnAds.androidlib`, Java package `com.riseon.ads`: `FullScreenCover`, `FullScreenCoverActivity`, `HalfScreenCover`, `BaseCover`. C# calls them through `CoverPlatformAndroid` (`AndroidJavaClass.CallStatic`).

- **The full-screen cover is an Activity**: only an Activity on top makes the system pause Unity below, as an ad Activity does. Nothing calls `UnityPlayer.pause()`.
  - The `RiseOnFullScreenCoverTheme` theme is **opaque**. `Theme.Translucent` tells WindowManager the window may not cover everything, so the Activity below stays VISIBLE, and whenever this window is not fully drawn the compositor fills the gap with Unity's last frame: the game shows through. `windowBackground` is black, `windowAnimationStyle` is `@null`.
  - **No `android:noHistory`**: that flag finishes the Activity as soon as it stops, but an ad Activity opening on top stops it, so the cover would die exactly when it is needed.
  - While the cover is up, `Start` does nothing (and `singleTop` blocks a second one). Back is swallowed on purpose (`onBackPressed` plus the predictive back callback).
- **The half cover is a window** (Dialog) `TYPE_APPLICATION_SUB_PANEL`, `Gravity.BOTTOM`, `FLAG_NOT_FOCUSABLE`, exactly `panelHeight` high: a **short window**, so the strip above is not in its input region.
  - Android orders windows by type, then by **the order they were added**; there is no insert API. The half-screen ad is also a `SUB_PANEL`, so the cover is below it **only because it was added first**. `Prepare` adds and hides it in the same message (the first frame is drawn after both, so nobody sees it). `Reveal` and `Conceal` set the decor view `VISIBLE` or `GONE` **directly**, not through `Dialog.show()`, which would add a window that is not added (for example after the Activity died) again, on top. The height changes through `Window.setLayout`, in place.
  - `Prepare` must come **before** the ad's `Show`, **from the same side** of the UI thread: both commands are posted to the main looper, so their order holds. A command called from the UI thread runs immediately, while a posted one does not.
- Every call hops to the main thread through `BaseCover.RunOnMainThread` (a Handler on the main looper, not `Activity.runOnUiThread`, which has nothing to post to when the Activity is null).

## iOS

`Native/ROAdsCover.mm`, called from C# through `CoverPlatformIOS` (`DllImport`). All C functions `dispatch_async` to the main queue.

- Both covers are **subviews** of the Unity view, inserted by rank (`ROAdsInsertSubviewAtTier`: set `layer.name = "riseon.layer.<rank>"`, insert right below the first subview from the bottom with a higher rank, else `addSubview:`). Do not use `zPosition`: UIKit hit-tests in the order of the `subviews` array. The order in which views arrive does not matter.
  - Not a `UIWindow`: `windowLevel` ranks above **everything**, including the ads the mediation SDK presents.
  - Not presented: a view controller can present only one thing, and the cover would take that slot just when the SDK needs it for the ad.
- The half cover is a container over the whole host view whose `hitTest:` returns "not me" everywhere outside the panel. The panel is `panelHeight` high (points, fractions kept; rounds to ⅓pt on a 3x screen). `Prepare` adds it with `hidden = YES`.
- **Pause**: the full-screen cover calls `UnitySetPlayerPause` and **keeps** it. `UnitySetPlayerPause` is a flag, not a counter, and every full-screen ad (of every SDK, RiseOn's native ads included) pauses when it opens and **resumes when it closes**, while the cover is still up. No event reports that, so `ROAdsPauseGuard`, a `CADisplayLink` (common run loop modes) that lives only while the cover is up, reads `UnityIsPaused()` every frame and pauses again if it was cleared (logged once per cover). **One frame** of the game may run after the ad closes, hidden behind the cover. `Hide` without a cover leaves the flag alone, so it cannot resume a game that an ad is holding.

## Editor

`CoverPlatformEditor` and `EditorCover` (a separate Screen Space Overlay canvas, `DontDestroyOnLoad`).

- You see the fake full-screen ad via `FullScreenAd` and the cover via `FullScreenCover`. Both use the same sorting order, so do not infer from the number which of two ad canvases is shown on top.
- Hidden means `Canvas.enabled = false` (it keeps its place). The area is an `Image` with `raycastTarget` even when transparent, like the window on a device.
- The Editor cover does not pause the game. The full-screen chain holds its own `EditorPause()` handles for gameplay and audio from `com.riseon.core.pause` and releases them on Unity's thread when it completes. Nested handles from your game or menus keep their own ownership. Ads does not also call the legacy `IEditorPauseHandler`.
- Calls from other threads are posted to the Unity thread through the `SynchronizationContext` captured at `BeforeSceneLoad` (`EditorThread`).
- **Device hazards do not reproduce**: the Editor still runs every `Update` at time scale 0, so a `Hide` that would never arrive on a device still arrives here.
- The `RiseOn.Ads.Platforms.Editor` asmdef uses `defineConstraints: ["UNITY_EDITOR", "ODIN_INSPECTOR_4_1"]` with `includePlatforms: []`, **not** `includePlatforms: ["Editor"]`: Unity forbids `AddComponent` of an editor-only MonoBehaviour.

## Not yet checked on a device

- Android: does a `Prepare`d, hidden (decor `GONE`) window really take no touches, and does it keep its place under the ad after many `Reveal` / `Conceal` turns? Check with `adb shell dumpsys window windows`.
- iOS: not yet built (Windows cannot compile Obj-C++).
