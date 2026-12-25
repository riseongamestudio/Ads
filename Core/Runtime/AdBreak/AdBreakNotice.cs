using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>What an <see cref="AdBreakView"/> shows: the call's options over the page's.</summary>
    public readonly struct AdBreakNotice {
        /// <summary>The countdown; 0 with <see cref="AdBreakStart.Button"/>.</summary>
        public readonly float Seconds;

        public readonly string Title, Message;

        /// <summary>Null with <see cref="AdBreakStart.Countdown"/>.</summary>
        public readonly string StartText;

        /// <summary>Null before an ad without a reward, which the player cannot skip.</summary>
        public readonly string SkipText;

        /// <summary>Null for none.</summary>
        public readonly Sprite Icon;

        public bool CanSkip => SkipText != null;

        public bool HasStart => StartText != null;

        internal AdBreakNotice(float seconds, string title, string message, Sprite icon, string startText, string skipText) {
            Seconds   = seconds;
            Title     = title;
            Message   = message;
            Icon      = icon;
            StartText = startText;
            SkipText  = skipText;
        }
    }
}