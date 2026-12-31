# AdMob.Native integration contract

[← Main README](../README.md)

This page covers lifecycle, threads, caching and coordinates for game developers. Maintainers: see [Android](Platforms/Android/README.md), [iOS](Platforms/iOS/README.md) and [Editor](Platforms/Editor/README.md) for platform constraints. For the layout of each form, theme, text, safe area, CTA and AdChoices, see [The interface the player sees](../README.md#the-interface-the-player-sees).

## Threads and callbacks

Events and callbacks arrive on Unity's main thread, in the order native reported them. With `RaisesEventsOnNativeThread` they stay on the native thread: Android delivers them on a separate HandlerThread so C# callbacks run while Unity is paused under a full-screen ad, iOS finds the client by instance ID through a static trampoline, and the Editor calls directly.

`RectAd.Show(onDisplayed)` calls back once, for the current show only. `Hide`, `SetSize` and `Dispose` cancel pending callbacks; a display callback or display error from an old show never reaches the new one. An overlay completion carries its show ID, so an old completion cannot end a new show. Load and revenue events belong to the unit or placement, not to one slot.

## Cache and errors

Create placements early and set `CacheSize` to the number of ads you need ready. Placements with the same ad unit and mute mode share one pool, whose capacity is the largest they ask for. An overlay loads after you call `Load` once and then reloads by itself; a rect slot joins the pool as soon as it is created, even before it has a size. Ads expire after one hour. An ad that was never displayed goes back to the pool in age order and remembers the sizes it did not fit.

Keep a placeholder under a rect slot, because `Show` may have to wait for an ad. `Hide` returns an ad that was not displayed; an ad displayed for less than 4 seconds stays with that slot. A visible slot gets a new ad after about 30 seconds on screen, only once a replacement is ready. A video needs media at least 120 dp/pt; if a unit mostly serves video to a small slot, make the slot bigger or set the unit's Media type to Image.

| Result | Meaning and what to do |
|---|---|
| `Loaded` | Loaded. `LoadedAdInfo` gives the cache counts, network name and response id of the ad that just loaded. |
| `LoadFailed`, SDK code other than 0 | The SDK code is kept; `Message` has the original error, pool status and retry delay. Not every error is a no-fill. |
| `LoadFailed`, code -1 | Internal load error or SDK error code 0; an SDK error keeps its original code, and domain if any, in the message. |
| `DisplayFailed`, code -2 or -1 | The native view failed to present, or the show was rejected. Read the message and check readiness before you try again. |
| `AdError.PoolStalled` (-3) | Five ads in a row did not fit any slot asking for them; change the size or media type. The pool tries again when a new size is asked for. |

`Paid` gives an `AdInfo` with source, unit, placement, value and currency; its constructor is internal to the package. The value is in currency units on both platforms (the Android bridge converts from micros).

## Build and initialize

Install Google Mobile Ads and Odin as the main README describes. Desktop and WebGL builds pass the build check without a mobile ID. There, the pack logs an error at startup and creates no native client; later calls do not repeat the error. Real ads need Android or iOS; the Editor has a preview. On Android, select Standard in Google Mobile Ads Settings. With the AdMob adapter installed, the Ads page shows the same error at the top.

Create ads after the `SubsystemRegistration` bootstrap and after the Google SDK initializes. On a supported platform, a missing platform bootstrap throws `InvalidOperationException` when you create the ad. Maintainers: keep `AlwaysLinkAssembly` for the two transports, because no scene references their bootstrap. The Editor compiles both Android and iOS so C# errors show early; a player build has only its platform's transport. The preview assembly is a runtime assembly (so it can add uGUI MonoBehaviours), constrained to `UNITY_EDITOR` and Odin.

## Layering, pause and control

The pack's views follow the [layer table](../README.md#layer-order). On Android, add a cover for a half screen ad before the ad, then only hide and show it to keep the order. iOS uses `layer.name` ranks; in the Editor, keep your canvases below the `NativeAdEditorLayers` values.

An Android full-screen ad is an Activity, so the system pauses Unity; iOS uses `UnitySetPlayerPause`. `UnitySetPlayerPause` does not count owners, so add your own pause if something else must keep the game paused. The preview does not change `Time.timeScale`; panels and rect slots do not pause. A panel raises `Displayed` when it has finished sliding, and the cooldown starts then. A `RedirectOnClose` close hides at once while the SDK screen opens; wait for the event instead of guessing from the touch. The pack adds no click behavior of its own that the SDK does not support.

## Integration

The pack only loads and shows ads. All game rules (remove-ads purchase, frequency, remote config flags, test mode) run in your game, before it calls the pack.

**Create placements.** Each placement is one instance that lives as long as the app. Create it once at startup, after Google Mobile Ads has initialized:

| Common placement | Type | Notes |
|---|---|---|
| App open, interstitial, end card | `FullScreenAd` | `Close` sets the close button and countdown |
| Collapsible (bottom of the screen) | `HalfScreenAd` | `HeightRatio` is the part of the screen it covers |
| List item, MRec | `RectAd` | One instance per slot, sized with `SetSize` |

- `Format` is the placement name you choose; it comes with `Paid`, so you can record revenue per placement.
- A placement that shows a second ad right after the first closes (an ad chain) needs `CacheSize` 2. If a screen shows several slots at once, set `CacheSize` to the number of slots.
- Overlay: call `Load()` once after creating it; the pack reloads and retries. A rect slot loads from the moment it is created, so create it early.
- Call `Show()` when `IsReady()`; the result arrives through `Displayed` / `DisplayFailed` / `Hidden`.

**Callback thread.** All pack events arrive on Unity's main thread unless the placement sets `RaisesEventsOnNativeThread`.

**Behind a half screen ad.** A layer that must sit tight against the panel edge (for example a cover that holds the place while an ad chain swaps ads) should use `HalfScreenAd.PanelHeight` as is, in platform units; do not compute it yourself. On Android that layer must be a `TYPE_APPLICATION_SUB_PANEL` window **added before** the ad's `Show`, from the same calling thread so the two posts keep their order, and only hidden or shown after that. On iOS, use rank `1000` from the table.

**Slide-in.** With `Show(slideIn: true, ...)`, `Displayed` fires when the slide ends, so wait for that event before you change anything that depends on the ad being on screen.

**From uGUI.**
- One `RectAd` per slot: call `SetSize(sizePx)` once the slot is measured (and again when it resizes), then `SetPosition(positionPx)` and `Show(onDisplayed)`; `Hide()` when the slot leaves the screen or its screen closes, `Dispose()` when the slot is gone.
- Measure the slot after `Canvas.ForceUpdateCanvases()`. On a Screen Space Overlay canvas, the world coordinates of a `RectTransform` are screen pixels: multiply the corners of the rect (minus padding) by `localToWorldMatrix`. The pack takes a **top-left origin**, so `y = Screen.height − top`.
- The corner radius is fixed at 12 dp/pt.
- Show only when the slot is **entirely** in the viewport; if it is clipped, hide it.
- The pack draws nothing without an ad, so keep a placeholder of your own under the slot.

**Editor.** Keep your game canvases below the smallest `NativeAdEditorLayers` value (see [Layer order](../README.md#layer-order)).
