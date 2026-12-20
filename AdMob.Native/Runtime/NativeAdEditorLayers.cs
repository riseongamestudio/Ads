namespace RiseOn.Ads.AdMob.Native {
    /// <summary>
    /// The sorting orders of the Editor's native ad previews, each on a Screen Space Overlay canvas: the code that shows the ads sets them to fit the stack its own Editor layers draw, with the game's canvases below.<br/>
    /// The defaults use 30000, the OS preview sorting order; keep game canvases below it.
    /// </summary>
    public static class NativeAdEditorLayers {
        public const int DefaultOrder = NativeAdPreviewSettings.MinimumOrder;
        public static int RectAd     = DefaultOrder;
        public static int HalfScreen = DefaultOrder;
        public static int FullScreen = DefaultOrder;

        /// <summary>Resolves a standalone preview default without overriding adapter-owned layer values.</summary>
        public static int Resolve(int configured) => NativeAdPreviewSettings.Resolve(configured);
    }
}