using System;
using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>
    /// How each format shows, whichever mediation serves it, the same on both platforms.<br/>
    /// A mediation reads it from <see cref="IAdMediationContext.Formats"/> and turns it into its SDK's terms.<br/>
    /// The formats with nothing to set have no entry.
    /// </summary>
    [Serializable]
    public sealed class AdFormatSettings {
        [SerializeField]
        internal AdBannerSettings banner = new();

        [SerializeField]
        internal AdMRecSettings mRec = new();

        [SerializeField]
        internal AdNativeFullScreenSettings nativeInterstitial = new(new AdCloseSettings { Cooldown = 5, CloseSide = AdCloseSide.Random, TimerSide = AdTimerSide.OppositeOfClose });

        [SerializeField]
        internal AdNativeFullScreenSettings nativeAppOpen = new(new AdCloseSettings { Cooldown = 3, CloseSide = AdCloseSide.Random, TimerSide = AdTimerSide.OppositeOfClose });

        [SerializeField]
        internal AdNativeFullScreenSettings nativeEndCard = new(new AdCloseSettings { Cooldown = 0, CloseSide = AdCloseSide.Random, TimerSide = AdTimerSide.OppositeOfClose });

        [SerializeField]
        internal AdCollapsibleSettings nativeCollapsible = new();

        // Providers create MRec once. Keep its edge identical for the native view, preview and inset.
        internal AdFormatSettings ForSession() {
            var copy = (AdFormatSettings) MemberwiseClone();
            copy.mRec = mRec.Snapshot();
            return copy;
        }

        public AdBannerSettings Banner => banner;
        public AdMRecSettings MRec => mRec;
        public AdNativeFullScreenSettings NativeInterstitial => nativeInterstitial;
        public AdNativeFullScreenSettings NativeAppOpen => nativeAppOpen;
        public AdNativeFullScreenSettings NativeEndCard => nativeEndCard;
        public AdCollapsibleSettings NativeCollapsible => nativeCollapsible;
    }
}