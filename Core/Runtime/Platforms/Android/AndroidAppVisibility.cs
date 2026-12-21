using System;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.Scripting;

namespace RiseOn.Ads.Platforms.Android {
    internal sealed class AndroidAppVisibility : AndroidJavaProxy, IDisposable {
        private const string Bridge = "com.riseon.ads.PlayerVisibility";
        private readonly Action<bool, long> notify;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform == RuntimePlatform.Android)
                AdAppVisibility.Install(callback => new AndroidAppVisibility(callback));
        }

        private AndroidAppVisibility(Action<bool, long> notify) : base(Bridge + "$Listener") {
            this.notify = notify;
            using var bridge = new AndroidJavaClass(Bridge);
            bridge.CallStatic("install", AndroidApplication.currentActivity, this);
        }

        [Preserve]
        public void changed(bool away, long elapsedRealtimeMs) => notify(away, elapsedRealtimeMs);

        public void Dispose() {
            using var bridge = new AndroidJavaClass(Bridge);
            bridge.CallStatic("uninstall", this);
        }
    }
}