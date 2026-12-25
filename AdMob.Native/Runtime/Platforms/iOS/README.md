# AdMob.Native on iOS

[← Integration contract](../../README.md) · [← Main README](../../../README.md)

The bridge uses the Google Mobile Ads pod that the Unity plugin adds to the Xcode project. C# calls Obj-C++ through `DllImport("__Internal")`; header and trampoline must match in order, parameter types and bool/string marshalling. A handle is retained when created and released once; do not use a wrapper after release.

## Units and threads

You pass the rect in pixels from the top-left corner of the screen. The bridge converts pixels to points with `UIScreen.nativeScale` at the boundary; `HalfScreenAd.PanelHeight` returns points. Obj-C++ touches UIKit on the main queue, and C# callbacks stay on the native calling thread. Maintainers: keep the delegate references static, with `[MonoPInvokeCallback]`, so IL2CPP has a live trampoline as long as native code holds the function pointer.

Revenue comes from `GADAdValue.value`, already in currency units: do not divide as for micros. NSError code 0 becomes failure code -1; the domain, original code and description are in `Message`. No-fill and other SDK errors keep the vendor code; read the details instead of lumping errors together.

## View, layer and pause

Asset views are registered after they are added to the `GADNativeAdView`; views that are not attached are not registered. Asset views turn off their own touch handling so the SDK can handle the click. The SDK draws AdChoices into the view assigned to it before the native ad is bound; creative, visibility and control follow the safe area as in the main README. Keep views managed by the SDK's Auto Layout out of the pack's manual frames.

Subviews are inserted with `layer.name = riseon.layer.<rank>` according to the layer table in the main README; a full-screen ad presents a controller over Unity, a panel or rect is a subview. A full-screen ad calls `UnitySetPlayerPause` when it shows and `UnitySetPlayerPause` when it closes; keep your game's other pause reasons, because this flag does not count owners. Panels and rects do not pause.

## When repairing bridges

Keep the generation checks for a rect through configure, show and hide and through the displayed and presentation-failed callbacks; also check Show A, Hide, Show B, then callback A. While the consumer holds an ad, the pool keeps the same record for it and returns that record. Compiling or comparing signatures on Windows does not replace Xcode, IL2CPP and devices.
