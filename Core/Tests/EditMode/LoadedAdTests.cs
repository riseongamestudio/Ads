using NUnit.Framework;

namespace RiseOn.Ads.Tests {
    public sealed class LoadedAdTests {
        [TestCase(null, null, "", "")]
        [TestCase("network", null, "network", "")]
        [TestCase(null, "response", "", "response")]
        [TestCase("network", "response", "network", "response")]
        public void PreservesSdkIdentityAndNormalizesMissingFields(string network, string id, string expectedNetwork, string expectedId) {
            var ad = new LoadedAd(AdFormat.Banner, "mediation", network, id);
            Assert.That(ad.Format, Is.EqualTo(AdFormat.Banner));
            Assert.That(ad.Mediation, Is.EqualTo("mediation"));
            Assert.That(ad.Network, Is.EqualTo(expectedNetwork));
            Assert.That(ad.AdId, Is.EqualTo(expectedId));
            Assert.That(ad.ToString(), Is.EqualTo($"mediation/{expectedNetwork} Banner {expectedId}"));
        }
    }
}