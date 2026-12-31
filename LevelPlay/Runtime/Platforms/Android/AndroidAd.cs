using System;
using UnityEngine;

namespace RiseOn.Ads.LevelPlay {
    internal sealed class AndroidAd : LevelPlayFullScreenAd {
        private readonly AndroidJavaObject ad;

        public AndroidAd(string adUnitId, bool rewarding, ILevelPlayFullScreenEvents events) {
            ad = new AndroidJavaObject("com.riseon.ads.levelplay.FullScreenAd", adUnitId, rewarding, new ListenerProxy(events));
        }

        public override void Load() => ad.Call("load");
        public override bool IsReady() => ad.Call<bool>("isReady");
        public override void Show(string placement) => ad.Call("show", UnityEngine.Android.AndroidApplication.currentActivity, placement);

        // LevelPlay's Android ads have no destroy: dropped, they go with the listener.
        public override void Destroy() {
            ad.Call("destroy");
            ad.Dispose();
        }

        // Dispatched by name: in step with com.riseon.ads.levelplay.FullScreenAdListener.
        private sealed class ListenerProxy : AndroidJavaProxy {
            private readonly ILevelPlayFullScreenEvents events;

            public ListenerProxy(ILevelPlayFullScreenEvents events) : base("com.riseon.ads.levelplay.FullScreenAdListener") {
                this.events = events;
            }

            public void onLoaded(string network, string adId) => events.OnLoaded(network, adId);
            public void onLoadFailed(int code, string message) => events.OnLoadFailed(code, message);
            public void onDisplayed() => events.OnDisplayed();
            public void onDisplayFailed(int code, string message) => events.OnDisplayFailed(code, message);
            public void onRewarded() => events.OnRewarded();
            public void onClosed() => events.OnClosed();
            public void onPaid(string adNetwork, string adUnitId, double revenue) => events.OnPaid(adNetwork, adUnitId, revenue);
        }
    }
}