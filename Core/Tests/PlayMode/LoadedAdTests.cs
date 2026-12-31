using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using UnityEngine;
using UnityEngine.TestTools;

namespace RiseOn.Ads.Tests.PlayMode {
    public sealed class LoadedAdTests {
        [UnityTest]
        public IEnumerator DispatchesEachLoadSnapshotOnThePlayerLoop() {
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            var host = new AdsHost(settings);
            var received = new List<LoadedAd>();
            AdsSdk.Loaded += received.Add;
            try {
                var context = host.BeginMediation(new Mediation());
                var ad = new LoadedAd(AdFormat.Banner, "test", "first network", "first response");
                context.ReportLoaded(ad);
                ad = new LoadedAd(AdFormat.Banner, "test", "refresh network", "refresh response");
                context.ReportLoaded(ad);
                yield return null;
                Assert.That(received.Count, Is.EqualTo(2));
                Assert.That(received[0].Network, Is.EqualTo("first network"));
                Assert.That(received[0].AdId, Is.EqualTo("first response"));
                Assert.That(received[1].Network, Is.EqualTo("refresh network"));
                Assert.That(received[1].AdId, Is.EqualTo("refresh response"));
            } finally {
                AdsSdk.Loaded -= received.Add;
                host.Dispose();
                Object.DestroyImmediate(settings);
            }
        }

        private sealed class Mediation : IAdMediation {
            public string Id => "test";
            public bool IsInitialized => true;
            public void ApplyConsent(in ConsentState consent) {}
            public UniTask InitializeAsync(IAdMediationContext context, IReadOnlyCollection<AdFormat> formats, CancellationToken cancellationToken) => UniTask.CompletedTask;
            public void Dispose() {}
        }
    }
}