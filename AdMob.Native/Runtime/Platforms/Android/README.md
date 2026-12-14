# AdMob.Native on Android

[← Integrated Contract ](../../README.md) · [← Main README ](../../../README.md)

Dev build Android select **Standard** in Assets > Google Mobile Ads > Settings. Bridge uses the native-ad class of Google Mobile Ads classic; Check the build to block Next-Gen before exporting. `androidlib` is Java source, does not include Google SDK: project receives SDK from Google Mobile Ads plugin.

## Threads and lifecycle

The maintainer holds the view command on the main Handler and the C# event on HandlerThread `RiseOnAdMobNativeEvents` . Unity is paused under ad Activity still needs to receive completion; Calling a C# listener right on the UI thread can block the UI. The event value, including the rect's generation, is captured before being placed into the queue. Java interface name/signature and `AndroidJavaProxy` C# must match; The maintainer checks the listener in the minified build.

Dev keeps the game's orientation; Full screen ad uses Activity according to host. Activity manages navigation/back and restore presentation when the player returns from the SDK screen; pack does not call `UnityPlayer.pause()` directly.

## Layering

| Form | Mechanism |
|---|---|
| Rect | Window `TYPE_APPLICATION_PANEL` |
| Half screen | Dialog `TYPE_APPLICATION_SUB_PANEL` |
| Full screen | Activity |

Dev adds a screen covering half the screen with type SUB_PANEL before calling ad's `Show` and keeps that window in the tree, only changing visibility. Do not infer subwindow order from the type value. Window uses the same edge-to-edge surface as the game; Native content is fitted in a safe area, background/blur overlaid below insets. Rect coordinates are pixels from the upper left corner of the screen. `HalfScreenAd.PanelHeight` returns Android pixel; dev uses an integer to place the layer next to the panel.

## When repairing bridges

The maintainer checks for old callbacks after Hide/Show or resize, metadata size does not fit across multiple consumers, and code load error 0. Error 0 from SDK is changed to -1, with SDK code and message in details. Layout/creative has its own test on the device; javac or compile C# does not validate video delivery, SDK interaction or safe area on the device.
