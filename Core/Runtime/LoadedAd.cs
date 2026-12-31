namespace RiseOn.Ads {
    /// <summary>The network and identifier of one loaded ad, as its mediation reported them.</summary>
    public readonly struct LoadedAd {
        public readonly AdFormat Format;
        public readonly string Mediation;
        public readonly string Network;
        public readonly string AdId;

        public LoadedAd(AdFormat format, string mediation, string network, string adId) {
            Format    = format;
            Mediation = mediation;
            Network   = network ?? "";
            AdId      = adId ?? "";
        }

        public override string ToString() {
            return $"{Mediation}/{Network} {Format} {AdId}";
        }
    }
}