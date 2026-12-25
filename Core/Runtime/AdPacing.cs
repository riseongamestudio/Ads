using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>
    /// A tool for the game's own pacing of a format: not before some seconds from launch, then not again before some seconds from its last display, nor before some seconds from a rewarded ad's.<br/>
    /// A field of the game's manager, so the page edits it, and each value takes a Remote Config key there while that pack is installed.<br/>
    /// It counts from <see cref="AdsSdk.SecondsSinceDisplay"/>, so it holds no state. Two formats that fill the same moment, such as an interstitial and a native interstitial at the same break, share one: <see cref="Allows(AdFormat, AdFormat)"/> counts from whichever of them showed last.
    /// </summary>
    [Serializable]
    public sealed class AdPacing {
        [SerializeField, LabelText("First After (s)"), Tooltip("Seconds from launch before the format's first show; 0 for none.")]
        private AdRemoteSetting<float> firstSeconds;

        [SerializeField, LabelText("Min Interval (s)"), Tooltip("Fewest seconds from the format's last display to its next show; 0 for none.")]
        private AdRemoteSetting<float> minIntervalSeconds;

        [SerializeField, LabelText("After Rewarded (s)"), Tooltip("Fewest seconds from a rewarded ad's display to the format's next show, as the player just chose to watch one; 0 for none.")]
        private AdRemoteSetting<float> afterRewardedSeconds;

        public AdPacing() : this(0, 0) { }

        public AdPacing(float firstSeconds, float minIntervalSeconds, float afterRewardedSeconds = 0) {
            if (float.IsNaN(firstSeconds) || float.IsNaN(minIntervalSeconds) || float.IsNaN(afterRewardedSeconds)) throw new ArgumentException("Pacing seconds must be numbers.");
            this.firstSeconds         = new AdRemoteSetting<float>(firstSeconds);
            this.minIntervalSeconds   = new AdRemoteSetting<float>(minIntervalSeconds);
            this.afterRewardedSeconds = new AdRemoteSetting<float>(afterRewardedSeconds);
        }

        private float FirstSeconds => firstSeconds.Value;
        private float MinIntervalSeconds => minIntervalSeconds.Value;
        private float AfterRewardedSeconds => afterRewardedSeconds.Value;

        /// <summary>The format may show now: past First After from launch before its first display, past Min Interval after one, and past After Rewarded after a rewarded ad's.</summary>
        public bool Allows(AdFormat format) {
            if (AdsSdk.SecondsSinceDisplay(AdFormat.Rewarded) is { } sinceRewarded && sinceRewarded < AfterRewardedSeconds) return false;

            return AdsSdk.SecondsSinceDisplay(format) is { } since ? since >= MinIntervalSeconds : Time.realtimeSinceStartupAsDouble >= FirstSeconds;
        }

        /// <summary>As <see cref="Allows(AdFormat)"/>.</summary>
        public bool Allows(AdFullScreenFormat format) {
            return Allows(format.ToFormat());
        }

        /// <summary>As <see cref="Allows(AdFormat)"/> for two formats that fill the same moment: Min Interval counts from whichever of them displayed last, First After holds until either has.</summary>
        public bool Allows(AdFormat format, AdFormat sharing) {
            if (AdsSdk.SecondsSinceDisplay(AdFormat.Rewarded) is { } sinceRewarded && sinceRewarded < AfterRewardedSeconds) return false;

            var since = Latest(AdsSdk.SecondsSinceDisplay(format), AdsSdk.SecondsSinceDisplay(sharing));
            return since is { } seconds ? seconds >= MinIntervalSeconds : Time.realtimeSinceStartupAsDouble >= FirstSeconds;

        }

        /// <summary>As <see cref="Allows(AdFormat)"/>, with Min Interval counted from the last full-screen ad of any format but the end card: for a moment that must not follow another ad too soon, such as an ad break.</summary>
        public bool AllowsAfterAnyAd() {
            if (AdsSdk.SecondsSinceDisplay(AdFormat.Rewarded) is { } sinceRewarded && sinceRewarded < Math.Max(AfterRewardedSeconds, MinIntervalSeconds)) return false;

            double? since = null;
            foreach (var format in anyAd) since = Latest(since, AdsSdk.SecondsSinceDisplay(format));
            return since is { } seconds ? seconds >= MinIntervalSeconds : Time.realtimeSinceStartupAsDouble >= FirstSeconds;
        }

        // The end card follows one of these, so it adds nothing but its own few seconds.
        private static readonly AdFormat[] anyAd = { AdFormat.Interstitial, AdFormat.NativeInterstitial, AdFormat.RewardedInterstitial, AdFormat.AppOpen, AdFormat.NativeAppOpen };

        private static double? Latest(double? a, double? b) => a is null ? b : b is null ? a : Math.Min(a.Value, b.Value);
    }
}