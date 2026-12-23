using System;
using System.ComponentModel;

namespace RiseOn.Ads {
    /// <summary>
    /// Where the Editor draws each ad layer: every layer is a Screen Space Overlay canvas above the game.<br/>
    /// Every layer uses the page's Editor Previews order in the OS range, without adding offsets.<br/>
    /// For mediations whose preview draws a layer of its own.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class AdsEditorLayers {
        // Set by the pack at launch, from the settings.
        internal static int lowest = 30000;

        /// <summary>The layers share one sorting order, so their spacing is zero.</summary>
        public const int Step = 0;

        /// <summary>Banner, MRec and every view nothing marks: views over the game on the device.</summary>
        public static int OverGame => lowest;

        /// <summary>The native in-feed cells and native MRec, windows over those views on the device.</summary>
        public static int NativeRect => lowest;

        public static int HalfScreenCover => lowest;

        /// <summary>The collapsible.</summary>
        public static int HalfScreenAd => lowest;

        public static int FullScreenCover => lowest;

        /// <summary>Every full-screen ad uses the configured OS preview sorting order.</summary>
        public static int FullScreenAd => lowest;
    }

    /// <summary>The page draws the field as a section: its value on the bar, the layers under it, each with the sorting order it takes from the value.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class AdsEditorLayersTableAttribute : Attribute { }
}