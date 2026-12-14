# AdMob.Native on iOS

[← Integrated Contract ](../../README.md) · [← Main README ](../../../README.md)

Dev uses the Google Mobile Ads pod exported by the Unity plugin. Bridge C# calls Obj-C++ via `DllImport("__Internal")` ; header and trampoline must have the same order, parameter type and bool/string marshalling. Handle is retained at creation and released once; dev does not reuse the wrapper after release.

## Units and threads

Dev transmits rect in pixels from the upper left corner of the screen. Bridge converts pixels to points with `UIScreen.nativeScale` at the boundary; `HalfScreenAd.PanelHeight` returns points. Obj-C++ manipulates UIKit on the main queue, C# callbacks keep the native calling thread intact. The maintainer keeps the delegate anchor static and `[MonoPInvokeCallback]` so that IL2CPP has a live trampoline as long as the native holds the function pointer.

Dev reads revenue in currency from `GADAdValue.value` ; do not divide micros. NSError code 0 is converted to failure code -1, while domain/original code/description is in `Message` . No-fill and other SDK errors keep vendor code; Dev reads the details instead of lumping every error into loss of life.

## View, layer and pause

The maintainer registers asset views after they are mounted in `GADNativeAdView` ; View options that are not attached are not registered. Asset view iOS turns off touch recognition so the SDK can handle the click. AdChoices drawn by the SDK in the view are provided before binding the native ad; creative, hide and control according to safe area as main README. Keep views managed by the SDK's Auto Layout out of the package's manual frame assignment.

Dev inserts subviews using the `layer.name = riseon.layer.<rank>` level according to the class table in the main README; full-screen present controller on Unity, panel/rect is the subview. Full screen ad calls `UnityPause(1)` when visible and `UnityPause(0)` when closed; The dev keeps the game's other pause reason because this flag does not count the owner. Panel/rect does not pause.

## When repairing bridges

The maintainer keeps generation rect via configure/show/hide and callback display/ presentation-failed; Check also Show A → Hide → Show B → callback A. The pool holds the record with the same identity while the ad is kept by the consumer, then returns the correct record to the warehouse. Compiling C# or comparing signatures on Windows does not replace Xcode/IL2CPP and iOS devices.
