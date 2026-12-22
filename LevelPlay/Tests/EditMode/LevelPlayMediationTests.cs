using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using RiseOn.Core;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Ads.LevelPlay.Tests {
    public sealed class LevelPlayMediationTests {
        private sealed class Listener : IAdShowListener {
            public int rewarded, closed;
            public readonly List<ResultError> failures = new();
            public void OnDisplayed() { }
            public void OnRewarded() => rewarded++;
            public void OnClosed() => closed++;
            public void OnFailed(ResultError error) => failures.Add(error);
        }

        [Test]
        public void ItServesInterstitialAndRewardedOnly() {
            var mediation = new LevelPlayMediation();
            Assert.AreEqual("levelplay", mediation.Id);
            foreach (AdFormat format in Enum.GetValues(typeof(AdFormat)))
                Assert.AreEqual(format is AdFormat.Interstitial or AdFormat.Rewarded, mediation.Supports(format), format.ToString());
        }

        [Test]
        public void ShowBeforeAnAdIsLoadedFails() {
            var listener = new Listener();
            new LevelPlayMediation().Show(AdFormat.Interstitial, "level_end", default, listener);
            Assert.AreEqual("levelplay", listener.failures.Single().VendorDomain);
        }

        [Test]
        public void StartingWithoutAnAppKeyFails() {
            var start = new LevelPlayMediation().InitializeAsync(null, Array.Empty<AdFormat>(), CancellationToken.None);
            var error = Assert.Throws<InvalidOperationException>(() => start.GetAwaiter().GetResult());
            StringAssert.Contains("app key", error.Message);
        }

        [Test]
        public void ARewardIsGrantedOnceAndBeforeTheClose() {
            var (events, listener) = Showing();
            events.OnRewarded();
            events.OnRewarded();
            Assert.AreEqual(1, listener.rewarded);
            events.OnClosed();
            events.OnClosed();
            Assert.AreEqual(1, listener.closed);
        }

        [Test]
        public void AFailedShowCarriesTheVendorCodeAndEndsTheShow() {
            var (events, listener) = Showing();
            events.OnDisplayFailed(509, "");
            events.OnClosed();
            var error = listener.failures.Single();
            Assert.AreEqual("Show", error.Operation);
            Assert.AreEqual("509", error.VendorCode);
            Assert.AreEqual("levelplay", error.VendorDomain);
            Assert.IsNotEmpty(error.Message);
            Assert.AreEqual(0, listener.closed);
        }

        [Test]
        public void SettingsNameEveryMissingKeyAndUnit() {
            var mediation = new LevelPlayMediation { interstitial = new AdUnitId("android-unit", null) };
            var checks = Assembly.Load("RiseOn.Ads.LevelPlay.Editor").GetType("RiseOn.Ads.LevelPlay.Editor.LevelPlayEditor", true)
                .GetMethod("Checks", BindingFlags.Static | BindingFlags.NonPublic);
            var formats = new[] { AdFormat.Interstitial, AdFormat.Rewarded, AdFormat.AppOpen };
            var issues = ((IEnumerable<IssueDescriptor>) checks.Invoke(null, new object[] { mediation, formats, BuildTarget.Android })).Select(issue => issue.message).ToList();
            Assert.AreEqual(3, issues.Count, string.Join("\n", issues));   // app key, Rewarded unit, App Open not served
            Assert.IsFalse(issues.Any(message => message.Contains("Interstitial")));
        }

        // A show in progress, as Show leaves it, with the events of the pack's native bridge.
        private static (ILevelPlayFullScreenEvents, Listener) Showing() {
            var mediation = new LevelPlayMediation();
            var listener = new Listener();
            typeof(LevelPlayMediation).GetField("listener", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mediation, listener);
            var type = typeof(LevelPlayMediation).GetNestedType("FullScreenEvents", BindingFlags.NonPublic);
            return ((ILevelPlayFullScreenEvents) Activator.CreateInstance(type, mediation, AdFormat.Rewarded), listener);
        }
    }
}