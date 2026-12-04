namespace RiseOn.Ads.AdMob.Native {
    /// <summary>
    /// The sorting orders of the Editor's native ad previews, each on a Screen Space Overlay canvas: the code that shows the ads sets them to fit the stack its own Editor layers draw, with the game's canvases below.<br/>
    /// The defaults use 30000, the OS preview sorting order; keep game canvases below it.
    /// </summary>
    public static class NativeAdEditorLayers {
        public static int RectAd     = 30000;
        public static int HalfScreen = 30000;
        public static int FullScreen = 30000;
    }
}