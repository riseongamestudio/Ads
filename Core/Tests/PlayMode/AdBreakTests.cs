using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using RiseOn.Core.Pause;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RiseOn.Ads.Tests.PlayMode {
    [UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
    public class AdBreakTests {
        private AdsSettings settings;
        private AdsHost host;
        private Mediation mediation;

        [SetUp]
        public void SetUp() {
            AdsSdk.ResetStatics();
            settings = ScriptableObject.CreateInstance<AdsSettings>();
            foreach (var format in new[] { AdFormat.Interstitial, AdFormat.RewardedInterstitial }) settings.formats.priorities[format] = new AdPlatformValue<AdPriorityList>(new AdPriorityList("break-test"));
            host = new AdsHost(settings);
            mediation = new Mediation();
            host.BeginMediation(mediation);
            host.FinishMediation(mediation, true);
        }

        [UnityTearDown]
        public IEnumerator TearDown() {
            host.Dispose();
            yield return null;
            Object.DestroyImmediate(settings);
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False, "Gameplay handle leaked");
            AdsSdk.ResetStatics();
        }

        [UnityTest]
        public IEnumerator CountsDownWhilePausedThenShowsTheAd() => UniTask.ToCoroutine(async () => {
            var task = Break().Run(new AdBreakOptions { Seconds = 1, Title = "Break" });
            Assert.That(IGameplayPauseHandler.IsPaused, Is.True);
            Assert.That(host.IsShowingFullScreen, Is.True);
            Assert.That(Shows("countdown"), Is.True);
            Assert.That(Shows("start"), Is.False);
            Assert.That(Shows("skip"), Is.False);
            Assert.That(Text("title"), Is.EqualTo("Break"));
            Assert.That(Text("message"), Is.EqualTo(settings.adBreak.message));
            await UniTask.WaitUntil(() => mediation.Shown.Count > 0);
            await UniTask.Yield();
            Assert.That(View, Is.Null);
            Assert.That(IGameplayPauseHandler.IsPaused, Is.True);
            mediation.Listener.OnDisplayed();
            mediation.Listener.OnClosed();
            Assert.That((await task).AnyDisplayed, Is.True);
            Assert.That(mediation.Shown, Is.EqualTo(new[] { AdFormat.Interstitial }));
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
        });

        [UnityTest]
        public IEnumerator OnlyARewardedInterstitialCanBeSkipped([Values] bool skip) => UniTask.ToCoroutine(async () => {
            var task = Break(AdFullScreenFormat.RewardedInterstitial).Run(new AdBreakOptions { Start = AdBreakStart.Button, Message = "50 coins" });
            Assert.That(Text("title"), Is.EqualTo(settings.adBreak.rewarded.title));
            Assert.That(Text("message"), Is.EqualTo("50 coins"));
            Assert.That(Shows("countdown"), Is.False);
            await UniTask.WaitUntil(() => View.Root.resolvedStyle.opacity >= 1);
            await UniTask.Yield();
            using (var press = NavigationSubmitEvent.GetPooled()) {
                press.target = View.Root.Q<Button>(skip ? "skip" : "start");
                View.Root.panel.visualTree.SendEvent(press);
            }

            if (!skip) {
                await UniTask.WaitUntil(() => mediation.Shown.Count > 0);
                mediation.Listener.OnDisplayed();
                mediation.Listener.OnRewarded();
                mediation.Listener.OnClosed();
            }

            var result = await task;
            Assert.That(result.Rewarded, Is.EqualTo(!skip));
            Assert.That(result.Skip, Is.EqualTo(skip ? AdChainSkip.Declined : AdChainSkip.None));
            Assert.That(mediation.Shown.Count, Is.EqualTo(skip ? 0 : 1));
            Assert.That(IGameplayPauseHandler.IsPaused, Is.False);
        });

        [UnityTest]
        public IEnumerator ShowsNoNoticeWithoutAnAd() => UniTask.ToCoroutine(async () => {
            mediation.Ready.Remove(AdFormat.Interstitial);
            var task = Break().Run(new AdBreakOptions());
            Assert.That(View, Is.Null);
            Assert.That((await task).AnyDisplayed, Is.False);
        });

        [Test]
        public void ThePackPopupHasEveryPart() => Assert.That(settings.adBreak.View.MissingParts(), Is.Empty);

        private AdChain Break(AdFullScreenFormat format = AdFullScreenFormat.Interstitial) => new AdChain(host, null).Then(format);
        private static AdBreakView View => Object.FindAnyObjectByType<AdBreakView>();
        private static string Text(string name) => View.Root.Q<TextElement>(name).text;
        private static bool Shows(string name) => View.Root.Q(name).style.display.value is DisplayStyle.Flex;

        private sealed class Mediation : IAdMediationFullScreen {
            public string Id => "break-test";
            public bool IsInitialized => true;
            public readonly HashSet<AdFormat> Ready = new() { AdFormat.Interstitial, AdFormat.RewardedInterstitial };
            public readonly List<AdFormat> Shown = new();
            public IAdShowListener Listener;

            public UniTask InitializeAsync(IAdMediationContext context, IReadOnlyCollection<AdFormat> formats, CancellationToken token) => UniTask.CompletedTask;
            public void ApplyConsent(in ConsentState state) { }
            public bool Supports(AdFormat format) => true;
            public bool IsReady(AdFormat format) => Ready.Contains(format);
            public bool CallsBackOffLoop(AdFormat format) => false;
            public bool ShowsFromAnyThread(AdFormat format) => false;

            public void Show(AdFormat format, string placement, in AdCloseSettings close, IAdShowListener listener) {
                Shown.Add(format);
                Listener = listener;
            }

            public void Dispose() { }
        }
    }
}