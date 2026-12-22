using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Bootstrap;
using RiseOn.Consent;
using RiseOn.Serialization;
using UnityEngine;
using UnityEngine.TestTools;

namespace RiseOn.Ads.Tests {
    public sealed class AdsBootTests {
        [Test] public void StartupDefaultsToBackgroundAndRequiresConsent() {
            Assert.That(AdsSdk.Boot.CreateDefaults().Background, Is.True);
            var declaration = new BootDeclaration();
            AdsSdk.Boot.Declare(declaration);
            var required = (IEnumerable<BootStep>)typeof(BootDeclaration).GetField("required", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(declaration);
            Assert.That(required, Does.Contain(ConsentSdk.Boot));
        }
        [Test] public void GeneratedCatalogUsesThePublicBootObjectsIdentity() {
            const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
            var type = typeof(BootStep).Assembly.GetType("RiseOn.Bootstrap.BootPlan");
            var plan = type.GetMethod("Catalog", Flags).Invoke(null, new object[] { null });
            var nodes = (System.Collections.IEnumerable)type.GetField("nodes", Flags).GetValue(plan);
            BootStep ads = null;
            foreach (var node in nodes) {
                var step = (BootStep)node.GetType().GetField("step", Flags).GetValue(node);
                if (step.Name is "Ads") ads = step;
            }
            Assert.That(ads, Is.SameAs(AdsSdk.Boot), "WhenReady must observe the instance that the catalog runs.");
        }
        [Test] public void GameCannotQueueRequestsBeforeStartup() {
            Assert.That(AdsSdk.IsReady, Is.False);
            Assert.That(AdsSdk.CanShow(AdFullScreenFormat.Interstitial), Is.False);
            Assert.That(AdsSdk.CanShowCollapsible, Is.False);
            Assert.DoesNotThrow(() => AdsSdk.ShowBanner());
            var shown = AdsSdk.ShowAsync(AdFullScreenFormat.Interstitial);
            Assert.That(shown.Status.IsCompleted(), Is.True, "An early show must not hold the game's flow.");
            Assert.That(shown.GetAwaiter().GetResult().Skip, Is.EqualTo(AdChainSkip.NotReady));
            Assert.That(AdsSdk.ShowCollapsibleAsync().GetAwaiter().GetResult(), Is.Zero);
            Assert.DoesNotThrow(AdsSdk.HideCollapsible);
            Assert.That(AdsSdk.Serves(AdFormat.Interstitial), Is.False);
            Assert.That(AdsSdk.SecondsSinceDisplay(AdFormat.Interstitial), Is.Null);
        }
        [Test] public async Task NoConfiguredMediationIsSkippedWithoutReadiness() {
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            using var host = new AdsHost(settings);
            var result = await host.InitializeAsync(default, CancellationToken.None);
            Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Skipped));
            Assert.That(result.Reason, Is.Not.Empty);
            Assert.That(host.IsInitialized, Is.False);
            UnityEngine.Object.DestroyImmediate(settings);
        }
        [Test] public async Task InitializationCompletesWithoutWaitingForAdLoad() {
            var mediation = new ProbeMediation("ok");
            var settings = Settings(mediation);
            using var host = new AdsHost(settings);
            var result = await host.InitializeAsync(default, CancellationToken.None);
            Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Succeeded));
            Assert.That(mediation.Starts, Is.EqualTo(1));
            Assert.That(host.IsInitialized, Is.True);
            Assert.That(result.Source, Is.EqualTo("Editor simulation"));
            UnityEngine.Object.DestroyImmediate(settings);
        }
        [Test] public async Task AllSdkFailuresKeepTheirOriginalExceptions() {
            var settings = Settings(new ProbeMediation("broken", true));
            using var host = new AdsHost(settings);
            var savedIgnoreFailingMessages = LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages = true;
            try {
                var error = await ThrowsExactlyAsync<AggregateException>(async () => await host.InitializeAsync(default, CancellationToken.None));
                Assert.That(error.InnerExceptions[0].Message, Is.EqualTo("vendor failure"));
                Assert.That(host.IsInitialized, Is.False);
            } finally { LogAssert.ignoreFailingMessages = savedIgnoreFailingMessages; UnityEngine.Object.DestroyImmediate(settings); }
        }
        [Test] public async Task PartialSdkFailureIsDegradedWithAnIdentifiableSource() {
            var settings = Settings(new ProbeMediation("ok"), new ProbeMediation("broken", true));
            using var host = new AdsHost(settings);
            var savedIgnoreFailingMessages = LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages = true;
            try {
                var result = await host.InitializeAsync(default, CancellationToken.None);
                Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Degraded));
                Assert.That(result.Source, Does.Contain("broken"));
                Assert.That(result.AllowsDependents, Is.True);
                Assert.That(host.IsInitialized, Is.True);
            } finally { LogAssert.ignoreFailingMessages = savedIgnoreFailingMessages; UnityEngine.Object.DestroyImmediate(settings); }
        }
        private static async Task<T> ThrowsExactlyAsync<T>(Func<Task> action) where T : Exception {
            try { await action(); }
            catch (Exception error) {
                Assert.That(error, Is.TypeOf<T>());
                return (T)error;
            }
            Assert.Fail("Expected " + typeof(T).FullName);
            return null;
        }
        private static AdsSettings Settings(params ProbeMediation[] mediations) {
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            var ids = new List<string>();
            foreach (var mediation in mediations) { settings.mediations.Add(new SerRef<IAdMediation>(mediation)); ids.Add(mediation.Id); }
            settings.formats.priorities[AdFormat.NativeInterstitial].value = new AdPriorityList(ids.ToArray());
            return settings;
        }
        private sealed class ProbeMediation : IAdMediation {
            private readonly bool fail;
            public string Id { get; }
            public bool IsInitialized { get; private set; }
            public int Starts;
            internal ProbeMediation(string id, bool fail = false) { Id = id; this.fail = fail; }
            public void ApplyConsent(in ConsentState consent) { }
            public UniTask InitializeAsync(IAdMediationContext context, IReadOnlyCollection<AdFormat> formats, CancellationToken token) {
                token.ThrowIfCancellationRequested(); Starts++;
                if (fail) throw new InvalidOperationException("vendor failure");
                IsInitialized = true; return UniTask.CompletedTask;
            }
            public void Dispose() { IsInitialized = false; }
        }
    }
}