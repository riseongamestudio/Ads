using UnityEngine;

[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace RiseOn.Ads.LevelPlay {
    internal static class AdPlatformBootstrap {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform is not RuntimePlatform.IPhonePlayer) return;
            LevelPlayFullScreenAd.Install((id, rewarding, events) => new IOSAd(id, rewarding, events));
        }
    }
}