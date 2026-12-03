using UnityEngine;

[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace RiseOn.Ads.LevelPlay {
    internal static class AdPlatformBootstrap {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform is not RuntimePlatform.Android) return;
            LevelPlayFullScreenAd.Install((id, rewarding, events) => new AndroidAd(id, rewarding, events));
        }
    }
}