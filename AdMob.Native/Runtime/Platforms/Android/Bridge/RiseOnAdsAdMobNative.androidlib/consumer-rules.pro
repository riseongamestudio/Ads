# C# constructs these bridges and invokes their public API by name through JNI.
-keep class com.riseon.ads.admobnative.OverlayAd { public *; }
-keep class com.riseon.ads.admobnative.RectAd { public *; }
-keep class com.riseon.ads.admobnative.BaseAd { public *; }
-keep interface com.riseon.ads.admobnative.NativeAdLoadListener { *; }
-keep interface com.riseon.ads.admobnative.NativeAdCompletedListener { *; }
-keep interface com.riseon.ads.admobnative.RectAdListener { *; }
