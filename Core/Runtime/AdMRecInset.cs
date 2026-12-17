using System;

namespace RiseOn.Ads {
    /// <summary>The MRec slot to avoid, in Unity Player pixels, without safe margins.</summary>
    public readonly struct AdMRecInset : IEquatable<AdMRecInset> {
        public AdScreenPosition Position { get; }
        public float HeightPx { get; }

        public AdMRecInset(AdScreenPosition position, float heightPx) {
            if (float.IsNaN(heightPx) || float.IsInfinity(heightPx) || heightPx < 0) throw new ArgumentOutOfRangeException(nameof(heightPx));

            Position = position;
            HeightPx = heightPx;
        }

        public bool Equals(AdMRecInset other) => Position == other.Position && HeightPx.Equals(other.HeightPx);
        public override bool Equals(object obj) => obj is AdMRecInset other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Position, HeightPx);
    }
}