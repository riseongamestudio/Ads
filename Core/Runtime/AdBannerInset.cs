using System;

namespace RiseOn.Ads {
    /// <summary>The banner slot to avoid, in Unity Player pixels, without safe margins.</summary>
    public readonly struct AdBannerInset : IEquatable<AdBannerInset> {
        public AdScreenPosition Position { get; }
        public float HeightPx { get; }

        public AdBannerInset(AdScreenPosition position, float heightPx) {
            if (float.IsNaN(heightPx) || float.IsInfinity(heightPx) || heightPx < 0) throw new ArgumentOutOfRangeException(nameof(heightPx));

            Position = position;
            HeightPx = heightPx;
        }

        public bool Equals(AdBannerInset other) => Position == other.Position && HeightPx.Equals(other.HeightPx);
        public override bool Equals(object obj) => obj is AdBannerInset other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Position, HeightPx);
    }
}