using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>How the ad after a notice opens.</summary>
    public enum AdBreakStart {
        /// <summary>By itself, when the countdown ends.</summary>
        Countdown

        /// <summary>When the player presses the start button.</summary>
      , Button
    }

    /// <summary>
    /// A notice before an interstitial or a rewarded interstitial: pass one to <see cref="AdsSdk.ShowInterstitialAsync(AdBreakOptions, string)"/> and the like, or to <see cref="AdChain.Run(AdBreakOptions)"/>.<br/>
    /// What is left null comes from Ad Break on the Ads page. The pack's popup and a game's own both follow every option.
    /// </summary>
    public sealed class AdBreakOptions {
        /// <summary>Whether the ad opens by itself after a countdown, or when the player presses the start button.</summary>
        public AdBreakStart? Start;

        /// <summary>The length of the countdown.</summary>
        public float? Seconds;

        public string Title;

        /// <summary>Before a rewarded interstitial it says what the player gets, and every call must pass it.</summary>
        public string Message;

        /// <summary>A picture above the title, such as the reward's; the countdown runs around it. It keeps its shape. With the Tight mesh, Unity's default for sprites, a round one fills the ring.</summary>
        public Sprite Icon;

        /// <summary>The button that opens the ad, with <see cref="AdBreakStart.Button"/>.</summary>
        public string StartText;

        /// <summary>The button that leaves the ad and its reward. It shows only before a rewarded interstitial.</summary>
        public string SkipText;
    }
}