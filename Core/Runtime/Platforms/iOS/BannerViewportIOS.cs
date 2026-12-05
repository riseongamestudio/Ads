using System.Runtime.InteropServices;
using UnityEngine;

namespace RiseOn.Ads.Platforms.IOS {
    internal static class BannerViewportIOS {
        [DllImport("__Internal")]
        private static extern float ROAdsViewWidth();

        [DllImport("__Internal")]
        private static extern float ROAdsScreenScale();

        [DllImport("__Internal")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool ROAdsIsDark();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform is not RuntimePlatform.IPhonePlayer) return;

            AdsToolkitView.isDark = ROAdsIsDark;
            BannerViewport.widthInUnits = ROAdsViewWidth;
            BannerViewport.nativePixelsPerUnit = ROAdsScreenScale;
        }
    }
}