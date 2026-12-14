# Contract integrates with AdMob.Native

[← Main README](../README.md)

Integration developers use this document for lifecycles, threads, caches, and coordinates. Maintainers see [Android ](Platforms/Android/README.md) , [iOS ](Platforms/iOS/README.md) and [Editor ](Platforms/Editor/README.md) ] for platform constraints. Layout of each form, theme, text, safe area, CTA and AdChoices in [Player interface sees ](../README.md#the-interface-the-player-sees) .

## Threads and callbacks

Dev keeps the handler securely on the calling thread: pack keeps the native callback thread, does not post itself to Unity. Android passes events through a separate HandlerThread so that the C# callback still runs when Unity pauses under a full screen ad; iOS uses static trampoline to look up clients by instance ID. Editor calls directly on the Editor thread. The Handler needs the Unity API to post itself to the player loop and pre-calculate the data that needs to be read synchronously.

Dev uses `RectAd.Show(onDisplayed)` for the correct show: callback is only received once for the current generation. `Hide` , `SetSize` and `Dispose` cancel pending callbacks; callback display or display error of the old turn does not take the callback of the new turn. The overlay carries the show ID in the completion, so the old completion does not end the new show. Recharge and revenue events belong to the unit/placement, not a separate callback of a cell.

## Cache and errors

Dev creates placement early, using `CacheSize` according to the ad number and needs available. Placements with the same unit and mute mode share the same pool; capacity is the maximum they require. Overlay calls `Load` once and then loads itself; rect joins the pool immediately upon creation, even before sizing. Ad expires after one hour; Ads that have not been displayed are returned to the warehouse according to age and keep the entire set of sizes that have been rejected through pickup/return attempts.

Dev keeps placeholder under rect because `Show` can wait for ad. `Hide` returned ad not displayed; The ad that has been displayed for less than 4 seconds is kept for that cell. The current cell rotates according to dwell and only changes after a replacement presentation is available. Video needs media at least 120dp/pt; The unit usually returns video to a small box, so the dev increases the box size or selects Media type Image.

| Result received by dev | Meaning and what devs do |
|---|---|
| `OnAdLoaded` | Loaded successfully; Use the cache number in `LoadedAdInfo` if status is needed. |
| `OnAdLoadFailed`, SDK code other than 0 | Keep SDK code; Read `Message` to see the original error, pool status, and retry schedule. Don't consider every error a no-fill. |
| `OnAdLoadFailed`, code -1 | Internal load error or SDK error code 0; SDK error keeps root code/domain if any and message in details. |
|  `OnDisplayFailed` / `OnAdDisplayFailed` , code -2 or -1 | Presentation native failed or show request was denied; Read messages, check readiness and display before making new requests. |
| `AdError.PoolStalled` (-3) | Five consecutive ads did not fit the positions they were applying for; dev edits size or media type. The pool tries again when there is an untried size. |

Dev reads `AdInfo` from `OnAdPaid` to record source, unit, placement, value and currency; constructor is internal to the package. iOS sends the value in monetary units, Android converts micros to monetary units before calling back to the game.

## Build and initialize

Dev installs Google Mobile Ads and Odin according to the main README. Player desktop/WebGL goes through the build check without needing to configure a mobile ID. Pack logs an error when initializing, does not create a native client on this player; The following API does not reproduce platform errors. Dev plays real ads using Android/iOS; preview available in Editor. Android must select Standard in Google Mobile Ads Settings. If the AdMob adapter is installed, the Ads page shows the same error at the top and has a **Use Standard** button.

Dev creates ad after bootstrap `SubsystemRegistration` and after Google SDK initializes. Missing platform bootstrap on supported platforms throws `InvalidOperationException` immediately upon creation. The maintainer keeps `AlwaysLinkAssembly` for two transports: there is no direct scene reference to bootstrap. Editor compiles both Android/iOS revealing early C# errors; player only contains the target platform's transport. Assembly preview uses constraint `UNITY_EDITOR` with Odin and is the runtime assembly to mount MonoBehaviour uGUI.

## Layering, pause and control

Dev coordinates the views of packs according to [class table ](../README.md#class-order) . Android adds a window that covers half the screen before the ad, then just hides/shows to keep the order. iOS uses level `layer.name` ; The editor places the game's canvas under the numbers `NativeAdEditorLayers` .

Android full-screen ads use Activity to let the operating system pause Unity; iOS uses `UnityPause(1/0)` . Dev automatically pauses the game because `UnityPause` doesn't count owners. Preview unchanged `Time.timeScale` ; panel and rect do not pause. `OnAdDisplayed` of the panel will slide until the panel has finished sliding before it plays, then cooldown begins. RedirectOnClose is hidden immediately when switching to the SDK screen; The dev waits for the event instead of figuring out when to switch from the touch operation. The pack does not call itself click behavior that the SDK does not support.

## A11. Integration

Pack only takes care of loading and displaying ads. All game policies — ad removal packs, frequency, remote config flags, test mode — are on the game side, before calling pack.

**Create placement.** Each placement is an instance that lives for the entire life of the app, created once at startup, after Google Mobile Ads has been initialized:

| Common placement | Type | Notes |
|---|---|---|
| App open, interstitial, end card | `FullScreenAd` |  `Close` determines the close button and countdown |
| Collapsible (bottom half of curtain) | `HalfScreenAd` |  `HeightRatio` is the part of the screen that is covered |
| List slot, MRec | `RectAd` | one instance per cell, size set to `SetSize`  |

-  `Format` is the placement name set by the game itself; It comes with `OnAdPaid` for the game to record revenue according to placement.
- Any placement that displays the second ad right after the first ad closes (ad string) should be set to `CacheSize` 2; If the screen displays multiple cells at the same time, the cell's `CacheSize` is equal to the number of cells.
- Overlay: call `Load()` once after creation; pack will reload and retry automatically. The box automatically loads from the moment it is created - created early so the ad can warm up before the box appears. Placements with the same ad unit id and mute mode share the same pool.
-  `Show()` when `IsReady()` ; Results returned via `OnAdDisplayed` / `OnAdDisplayFailed` / `OnAdHidden` .

**Callback thread.** All pack events arrive on the native thread, which may be different from the Unity thread. Anything that touches Unity in the handler must be sent to the main thread ( `UniTask.Post` , `SynchronizationContext` ...). Any value that needs to be read in a callback fired on a strange thread should be written immediately in the SDK's callback or pre-calculated in advance — don't let it be written via a post command to the main thread, because at the time of reading that command may not have run yet.

**The thing behind the ad half the screen** . Any layer that must fit tightly to the edge of the panel (for example, a smooth screen to hold the place when the ad string changes ad) gets `HalfScreenAd.PanelHeight` the entire base unit, don't calculate it yourself. On Android that class must be window `TYPE_APPLICATION_SUB_PANEL` **added before** `Show` of ad, on the same side of the calling thread (so that the two post commands maintain order), and from there just hide/show; on iOS set the `1000` level according to the table.

**Slip** . `Show(slideIn: true, ...)` : `OnAdDisplayed` fires when it misses, so anything you want to change when the admin *actually* goes on screen must wait for that event.

**Um from uGUI.**
- Each place is a `RectAd` : `SetSize(sizePx, roundCornerPx)` when the cell has been measured (recalled when the cell is resized), then `SetPosition(positionPx)` and `Show(onDisplayed)` ; `Hide()` when the cell leaves the screen or the screen containing it closes, `Dispose()` when the cell no longer exists.
- Measure the cell after `Canvas.ForceUpdateCanvases()` . With the Screen Space Overlay canvas, the world coordinates of `RectTransform` are the screen pixels: multiply the corners of the rect (minus padding) by `localToWorldMatrix` . Pack receives **origin top-left** coordinates, so `y = Screen.height − top` .
- The corner radius calculated in canvas units is converted to px by the coefficient of the rect itself: `scale = (topRight.x − topLeft.x) / rect width after subtracting padding` (= `lossyScale.x` ), `roundCornerPx = round(radius × scale)` .
- Show only when the cell is **entirely** in the viewport; If the box is cut, hide it.
- The pack doesn't draw anything without an ad - the box is empty until it's filled - so keep a game placeholder below the box.

**Editor.** The game's canvas must be below the minimum number of `NativeAdEditorLayers` (README Editor, Classification section).
