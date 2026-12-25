using Cysharp.Threading.Tasks;
using RiseOn.Platform;
using UnityEngine;

namespace RiseOn.Ads.Platforms.Editor {
    /// <summary>What a press on a fake ad opens: its page over the game, as a phone does. The fake ads' clocks wait while it is open.</summary>
    internal static class EditorAdPage {
        internal static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { IsOpen = false; }

        internal static void Open(string url) {
            if (IsOpen || string.IsNullOrEmpty(url)) return;
            OpenAsync(url).Forget();

            static async UniTaskVoid OpenAsync(string url) {
                IsOpen = true;
                try {
                    var result = await PlatformSdk.OpenWebPageAsync(url);
                    if (!result.IsSuccess) Debug.LogWarning($"Ads: the ad's page did not open. {result.Error.Message}");
                } finally {
                    IsOpen = false;
                }
            }
        }
    }
}