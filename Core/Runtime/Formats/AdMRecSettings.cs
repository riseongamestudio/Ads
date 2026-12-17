using System;
using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>How the MRec shows, whichever mediation serves it, on both platforms.</summary>
    [Serializable]
    public sealed class AdMRecSettings {
        internal const int HeightInUnits = 250;
        internal AdMRecSettings Snapshot() => (AdMRecSettings) MemberwiseClone();

        [SerializeField]
        private AdScreenPosition position = AdScreenPosition.Bottom;

        public AdScreenPosition Position => position;
    }
}