using UnityEngine;

namespace RiseOn.Ads.AdMob.Native.Platforms.Android {
    internal static class AdPlatformBootstrap {
        // Editor compiles both transports; only the matching player installs this one.
        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform is not RuntimePlatform.Android) return;

            AdPlatformRegistry.Install(new AdPlatform());
        }
    }
}