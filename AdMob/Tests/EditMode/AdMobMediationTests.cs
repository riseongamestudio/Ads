using System.Collections.Generic;
using NUnit.Framework;
using RiseOn.Core;

namespace RiseOn.Ads.AdMob.Tests {
    public sealed class AdMobMediationTests {
        private sealed class Listener : IAdShowListener {
            public int rewarded, closed;
            public readonly List<ResultError> failures = new();
            public void OnDisplayed() { }
            public void OnRewarded() => rewarded++;
            public void OnClosed() => closed++;
            public void OnFailed(ResultError error) => failures.Add(error);
        }

        [Test]
        public void ItAnswersToTheIdOfThePriorityList() => Assert.AreEqual("admob", new AdMobMediation().Id);

        [Test]
        public void ItServesFullScreenFormatsOnlyThroughTheFullScreenPath() {
            var mediation = new AdMobMediation();
            foreach (var format in new[] { AdFormat.Interstitial, AdFormat.Rewarded, AdFormat.RewardedInterstitial, AdFormat.AppOpen, AdFormat.NativeInterstitial })
                Assert.IsTrue(mediation.Supports(format), format.ToString());
            Assert.IsFalse(mediation.Supports(AdFormat.Banner));
        }

        [Test]
        public void ShowBeforeAnAdIsLoadedFailsSoTheChainGoesOn() {
            var mediation = new AdMobMediation();
            var listener = new Listener();
            Assert.IsFalse(mediation.IsReady(AdFormat.Rewarded));
            mediation.Show(AdFormat.Rewarded, "revive", default, listener);
            Assert.AreEqual(1, listener.failures.Count);
            Assert.AreEqual("Show", listener.failures[0].Operation);
            Assert.AreEqual("admob", listener.failures[0].VendorDomain);
            Assert.AreEqual(0, listener.rewarded + listener.closed);
        }

        [Test]
        public void TheDebuggerSaysWhyItCannotOpen() {
            string answer = null;
            new AdMobMediation().OpenDebugger(result => answer = result);
            Assert.AreEqual("AdMob has not started", answer);
        }
    }
}