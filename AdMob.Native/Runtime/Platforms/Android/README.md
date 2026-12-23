# AdMob.Native on Android

[← Integration contract](../../README.md) · [← Main README](../../../README.md)

For an Android build, select **Standard** in Assets > Google Mobile Ads > Settings. The bridge uses the classic Google Mobile Ads native ad classes; a build check rejects Next-Gen. The `androidlib` is Java source and does not include the Google SDK: the project gets the SDK from the Google Mobile Ads plugin.

## Threads and lifecycle

View commands run on the main Handler, and C# events on the HandlerThread `RiseOnAdMobNativeEvents`. Unity is paused under an ad Activity and still needs the completion; calling a C# listener on the UI thread can block the UI. Event values, including the rect's generation, are captured before they are queued. The Java interface names and signatures must match the C# `AndroidJavaProxy`; check the listeners in a minified build.

The ad keeps your game's orientation. The full-screen Activity handles navigation and Back and restores the ad when the player returns from an SDK screen. The pack does not call `UnityPlayer.pause()` directly.

## Layering

| Form | Mechanism |
|---|---|
| Rect | Window `TYPE_APPLICATION_PANEL` |
| Half screen | Dialog `TYPE_APPLICATION_SUB_PANEL` |
| Full screen | Activity |

A cover behind a half screen ad must be a `SUB_PANEL` window added before the ad's `Show`, stay in the window tree, and only change visibility. Do not infer the order of subwindows from their type values. Windows use the same edge-to-edge surface as the game; native content fits the safe area and the background or blur extends under the insets. Rect coordinates are pixels from the top-left corner of the screen. `HalfScreenAd.PanelHeight` returns Android pixels; use it as an integer to place a layer next to the panel.

## When repairing bridges

Check for stale callbacks after Hide/Show or a resize, for ads that do not fit and are passed between consumers, and for load error code 0. An SDK error 0 is changed to -1, with the SDK code and message in the details. Compiling Java or C# does not verify video, SDK interaction, layout or safe area on a device.
