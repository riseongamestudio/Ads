using System;
using System.Reflection;
using NUnit.Framework;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.Ads.Tests {
    public sealed class ReturnAdLifecycleTests {
        [TestCase(false)]
        [TestCase(true)]
        public void AppOpenSelectsExactlyOneReturnSignal(bool includePauses) {
            const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(DefaultAdsManager);
            var toggle = type.GetField("includeUnityPauses", Fields);
            var manager = new DefaultAdsManager();
            Assert.IsTrue(toggle.IsDefined(typeof(SerializeField), false));
            Assert.IsFalse((bool)toggle.GetValue(manager));
            type.GetField("bannerAutoShow", Fields).SetValue(manager, false);
            var format = type.GetField("returnAd", Fields);
            format.SetValue(manager, Enum.Parse(format.FieldType, "None"));
            try {
                toggle.SetValue(manager, !includePauses);
                ((IAdsManager)manager).Started();
                toggle.SetValue(manager, includePauses);
                ((IAdsManager)manager).Started();
                ((IAdsManager)manager).Started();
                Assert.AreEqual(includePauses ? 0 : 1, Count(nameof(AdsSdk.PlayerReturned)));
                Assert.AreEqual(includePauses ? 1 : 0, Count(nameof(AdsSdk.UnityResumed)));
            } finally {
                var handler = (Action<double>)Delegate.CreateDelegate(typeof(Action<double>), manager, type.GetMethod("OnPlayerReturned", Fields));
                AdsSdk.PlayerReturned -= handler;
                AdsSdk.UnityResumed -= handler;
            }

            int Count(string name) {
                var evt = typeof(AdsSdk).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);
                var handlers = (Delegate)evt.GetValue(null);
                return handlers == null ? 0 : Array.FindAll(handlers.GetInvocationList(), item => ReferenceEquals(item.Target, manager)).Length;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ComingBackFromASystemScreenIsNotAVisit(bool closedWhileAway) {
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            int visits = 0;
            Action<double> count = _ => ++visits;
            AdsSdk.PlayerReturned += count;
            AdsSdk.UnityResumed += count;
            try {
                using var host = new AdsHost(settings);
                typeof(AdsHost).GetProperty(nameof(AdsHost.IsInitialized)).SetValue(host, true);

                var purchase = PlannedLeave.Begin();
                host.OnApplicationPause(true);
                if (closedWhileAway) purchase.Dispose();
                host.OnApplicationPause(false);
                purchase.Dispose();
                Assert.AreEqual(0, visits);

                host.OnApplicationPause(true);
                host.OnApplicationPause(false);
                Assert.AreEqual(2, visits, "The next real visit raises both signals.");
            } finally {
                AdsSdk.PlayerReturned -= count;
                AdsSdk.UnityResumed -= count;
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test] public void ColdStartAndUnpairedResumesAreIgnored() {
            var visit = new AdReturnSession();
            Assert.IsFalse(visit.Return(0, false, out _));
            Assert.IsFalse(visit.Return(10000, false, out _));
        }

        [Test] public void DuplicateEventsCountOnlyOneTripFromFirstDeparture() {
            var visit = new AdReturnSession();
            Assert.IsTrue(visit.Leave(50, false));
            Assert.IsFalse(visit.Leave(1000, false));
            Assert.IsTrue(visit.Return(2050, false, out var seconds));
            Assert.AreEqual(2d, seconds);
            Assert.IsFalse(visit.Return(2060, false, out _));
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void BlockedTripCannotConsumeTheNextHomeVisit(bool blockDeparture, bool blockReturn) {
            var visit = new AdReturnSession();
            visit.Leave(0, blockDeparture);
            Assert.IsFalse(visit.Return(5000, blockReturn, out _));
            Assert.IsFalse(visit.Return(5010, false, out _));
            Assert.IsTrue(visit.Leave(5020, false));
            Assert.IsTrue(visit.Return(5270, false, out var seconds));
            Assert.AreEqual(.25, seconds);
        }

        [Test] public void ReversedTimestampsConsumeThePairWithoutReturning() {
            var visit = new AdReturnSession();
            Assert.IsTrue(visit.Leave(100, false));
            Assert.IsFalse(visit.Return(90, false, out _));
            Assert.IsFalse(visit.Return(150, false, out _));
        }

        [Test] public void ConsecutiveVisitsMeasureOnlyTheirOwnTime() {
            var visit = new AdReturnSession();
            for (var index = 0; index < 5; ++index) {
                Assert.IsTrue(visit.Leave(index * 1000, false));
                Assert.IsTrue(visit.Return(index * 1000 + index, false, out var seconds));
                Assert.AreEqual(index / 1000d, seconds);
            }
        }
    }
}