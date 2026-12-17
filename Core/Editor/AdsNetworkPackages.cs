using System;
using RiseOn.Core.Editor;

namespace RiseOn.Ads.Editor {
    /// <summary>The AdMob catalog and its action share the same package identity policy.</summary>
    public static class AdsNetworkPackages {
        public const string ActionId = "ads.admob.networks.change";
        public const string Prefix = "com.google.ads.mobile.mediation.";
        public static bool Supports(string name) {
            return name != null && name.StartsWith(Prefix, StringComparison.Ordinal) && name.Length > Prefix.Length;
        }
    }
}