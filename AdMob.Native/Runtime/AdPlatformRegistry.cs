using UnityEngine;

namespace RiseOn.Ads.AdMob.Native {
    internal static class AdPlatformRegistry {
        internal static IAdPlatform Installed { get; private set; }

        internal static bool IsSupported => Application.isEditor || Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize() {
            if (IsSupported) return;

            Installed = null;
            Debug.LogError($"AdMob.Native: native ads do not run on {Application.platform}, only on Android and iOS; nothing is shown");
        }

        // Called by the platform assembly's RuntimeInitializeOnLoadMethod
        // bootstrap, before any scene code can construct an ad.
        internal static void Install(IAdPlatform platform) {
            Installed = platform;
        }
    }
}