using System.Runtime.InteropServices;
using UnityEngine;

namespace RiseOn.Ads.Platforms.IOS {
    internal static class BannerViewportIOS {
        [DllImport("__Internal")]
        private static extern float ROAdsViewWidth();

        [DllImport("__Internal")]
        private static extern float ROAdsScreenScale();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform is not RuntimePlatform.IPhonePlayer) return;

            BannerViewport.WidthInUnits = ROAdsViewWidth;
            BannerViewport.NativePixelsPerUnit = ROAdsScreenScale;
        }
    }
}