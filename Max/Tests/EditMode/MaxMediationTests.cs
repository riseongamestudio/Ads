using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using RiseOn.Core;

namespace RiseOn.Ads.Max.Tests {
    public sealed class MaxMediationTests {
        private sealed class Listener : IAdShowListener {
            public int rewarded, closed;
            public readonly List<ResultError> failures = new();
            public void OnDisplayed() { }
            public void OnRewarded() => rewarded++;
            public void OnClosed() => closed++;
            public void OnFailed(ResultError error) => failures.Add(error);
        }

        [Test]
        public void ItServesInterstitialRewardedAndAppOpen() {
            var mediation = new MaxMediation();
            Assert.AreEqual("max", mediation.Id);
            foreach (AdFormat format in Enum.GetValues(typeof(AdFormat)))
                Assert.AreEqual(format is AdFormat.Interstitial or AdFormat.Rewarded or AdFormat.AppOpen, mediation.Supports(format), format.ToString());
        }

        [Test]
        public void ShowBeforeAnAdIsLoadedFails() {
            var mediation = new MaxMediation();
            var listener = new Listener();
            Assert.IsFalse(mediation.IsReady(AdFormat.Interstitial));
            mediation.Show(AdFormat.Interstitial, "level_end", default, listener);
            Assert.AreEqual("max", listener.failures.Single().VendorDomain);
        }

        [Test]
        public void ItNeverStartsInAGameForChildren() {
            var mediation = new MaxMediation();
            typeof(MaxMediation).GetField("childDirected", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mediation, true);
            var start = mediation.InitializeAsync(null, Array.Empty<AdFormat>(), CancellationToken.None);
            var error = Assert.Throws<InvalidOperationException>(() => start.GetAwaiter().GetResult());
            StringAssert.Contains("Child Directed", error.Message);
            Assert.IsFalse(mediation.IsInitialized);
        }

        [TestCase("No fill", "No fill"), TestCase("", "The ad failed with no message; look the vendor code up.")]
        public void SdkErrorsBecomeResultErrors(string sdkMessage, string message) {
            var info = new MaxSdkBase.ErrorInfo(new Dictionary<string, object> { { "errorCode", "204" }, { "errorMessage", sdkMessage } });
            var convert = typeof(MaxMediation).GetMethod("Failure", BindingFlags.Static | BindingFlags.NonPublic);
            var error = (ResultError) convert.Invoke(null, new object[] { "Load", info });
            Assert.AreEqual("Load", error.Operation);
            Assert.AreEqual(message, error.Message);
            Assert.AreEqual("204", error.VendorCode);
            Assert.AreEqual("max", error.VendorDomain);
        }
    }
}