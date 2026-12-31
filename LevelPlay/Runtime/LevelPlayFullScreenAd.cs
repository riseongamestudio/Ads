using System;
using UnityEngine;

namespace RiseOn.Ads.LevelPlay {
    internal interface ILevelPlayFullScreenEvents {
        void OnLoaded(string network, string adId);
        void OnLoadFailed(int code, string message);
        void OnDisplayed();
        void OnDisplayFailed(int code, string message);
        void OnRewarded();
        void OnClosed();

        /// <summary>Revenue in US dollars.</summary>
        void OnPaid(string adNetwork, string adUnitId, double revenue);
    }

    /// <summary>The platform bridge whose callbacks run without Unity's player loop.</summary>
    internal abstract class LevelPlayFullScreenAd {
        private static Func<string, bool, ILevelPlayFullScreenEvents, LevelPlayFullScreenAd> create;

        internal static void Install(Func<string, bool, ILevelPlayFullScreenEvents, LevelPlayFullScreenAd> factory) {
            create = factory;
        }

        public static LevelPlayFullScreenAd Create(string adUnitId, bool rewarding, ILevelPlayFullScreenEvents events) {
            if (create == null) throw new PlatformNotSupportedException($"LevelPlay's full-screen bridge is not installed for {Application.platform}");
            return create(adUnitId, rewarding, events);
        }

        public abstract void Load();
        public abstract bool IsReady();
        public abstract void Show(string placement);
        public abstract void Destroy();
    }
}