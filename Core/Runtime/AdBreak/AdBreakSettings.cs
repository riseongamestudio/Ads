using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>The notice before an ad, for the calls that ask for one: its look, and what a call does not say itself.</summary>
    [Serializable]
    internal sealed class AdBreakSettings {
        internal const string DefaultView = "RiseOnAdBreak";

        [SerializeField, LabelText("Custom View")]
        [Tooltip("The game's own popup: a prefab with an AdBreakView on its root. Empty for the pack's. Create Own copies the pack's into the game to restyle.")]
        internal AdBreakView customView;

        [SerializeField, BoxGroup("Interstitial"), InlineProperty, HideLabel] internal AdBreakDefaults interstitial = new() { title = "Ad break" };
        [SerializeField, BoxGroup("Interstitial"), LabelText("Message")] internal string message = "The game continues after a short ad.";

        // No message of its own: only the call knows what the player gets.
        [SerializeField, BoxGroup("Rewarded Interstitial"), InlineProperty, HideLabel] internal AdBreakDefaults rewarded = new() { title = "Free reward" };
        [SerializeField, BoxGroup("Rewarded Interstitial"), LabelText("Skip Text"), Tooltip("The button that leaves the ad and its reward. It is always there: Google requires it before a rewarded interstitial.")]
        internal string skipText = "No, thanks";

        internal AdBreakView View => customView != null ? customView : Resources.Load<AdBreakView>(DefaultView);

        internal AdBreakNotice Notice(AdBreakOptions options, bool rewarding) {
            var defaults = rewarding ? rewarded : interstitial;
            var counts   = (options.Start ?? defaults.start) is AdBreakStart.Countdown;
            return new AdBreakNotice(counts ? Mathf.Max(AdBreakDefaults.ShortestSeconds, options.Seconds ?? defaults.seconds) : 0, options.Title ?? defaults.title, options.Message ?? message, options.Icon
              , counts ? null : options.StartText ?? defaults.startText, rewarding ? options.SkipText ?? skipText : null);
        }
    }

    [Serializable]
    internal sealed class AdBreakDefaults {
        // Shorter than this nobody reads the notice.
        internal const float ShortestSeconds = 1;

        [SerializeField, LabelText("Start"), Tooltip("Countdown: the ad opens by itself when it ends.\nButton: the ad opens when the player presses the start button.")]
        internal AdBreakStart start;

        [SerializeField, LabelText("Seconds"), MinValue(ShortestSeconds), ShowIf(nameof(start), AdBreakStart.Countdown)] internal float seconds = 3;
        [SerializeField, LabelText("Start Text"), ShowIf(nameof(start), AdBreakStart.Button)] internal string startText = "Watch";
        [SerializeField, LabelText("Title")] internal string title;
    }
}