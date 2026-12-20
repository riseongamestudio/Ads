namespace RiseOn.Ads.AdMob.Native.Platforms.Editor {
    // Standalone previews default to 30000; callers can configure NativeAdEditorLayers before creating them.
    // The AdMob adapter maps all three fields to the shared Core preview sorting order.
    internal static class EditorSortingOrder {
        internal static int FullScreenAd => NativeAdEditorLayers.Resolve(NativeAdEditorLayers.FullScreen);

        internal static int HalfScreenAd => NativeAdEditorLayers.Resolve(NativeAdEditorLayers.HalfScreen);

        internal static int RectAd => NativeAdEditorLayers.Resolve(NativeAdEditorLayers.RectAd);
    }
}