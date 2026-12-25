using RiseOn.Core;
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core.Pause;
using UnityEngine;

namespace RiseOn.Ads {
    public enum AdChainSkip {
        None
      , NoStep
      , NotReady

        /// <summary><see cref="AdsSdk.SetSuppressed"/> holds the format back.</summary>
      , Suppressed

        /// <summary>Another full-screen chain owns the host.</summary>
      , Busy

        /// <summary>The player skipped the ad at its notice.</summary>
      , Declined
    }

    public readonly struct AdChainResult {
        /// <summary>How many steps displayed.</summary>
        public readonly int Displayed;

        /// <summary>A rewarding step earned its reward, or a rewarding step was suppressed and so granted it.</summary>
        public readonly bool Rewarded;

        /// <summary>Why nothing showed, when nothing did.</summary>
        public readonly AdChainSkip Skip;

        internal AdChainResult(int displayed, bool rewarded, AdChainSkip skip) {
            Displayed = displayed;
            Rewarded  = rewarded;
            Skip      = skip;
        }

        public bool AnyDisplayed => Displayed > 0;

        public override string ToString() => $"Displayed {Displayed}, rewarded {Rewarded}, skip {Skip}";
    }

    internal interface IAdChainHost {
        /// <summary>The mediations for a full-screen format, best first.</summary>
        IReadOnlyList<IAdMediationFullScreen> FullScreenCandidates(AdFormat format);

        /// <summary>How the format's ad offers to close when the show brings no close: the page's, for a native format.</summary>
        AdCloseSettings Close(AdFormat format);

        /// <summary>The popup of an ad break, the game's own or the pack's.</summary>
        AdBreakView BreakView { get; }

        /// <summary>The call's options over the page's.</summary>
        AdBreakNotice BreakNotice(AdBreakOptions options, bool rewarding);

        /// <summary>Any thread.</summary>
        bool TryBeginFullScreen(Action stop);

        /// <summary>Any thread.</summary>
        void EndFullScreen();

        /// <summary>Unity's thread, once a step displays.</summary>
        void Displayed(AdFormat format, string placement);

        /// <summary>Unity's thread: the rect ads (banner, MRec, native MRec, in-feed cells) off the screen while an ad the game shows through is up.</summary>
        void HideRectAds();

        /// <summary>Any thread: that ad gone, the rect ads back as the game wants them.</summary>
        void ShowRectAds();
    }

    /// <summary>
    /// Full-screen ads shown one after the other, such as an interstitial and the end card after it.<br/>
    /// The full-screen cover lies under them, so the game never shows where an ad does not reach nor between two steps, and keeps it paused; each step starts from the previous one's callback without the player loop, and the cover comes down after the last step, whatever failed.<br/>
    /// A first step whose mediation calls back through the player loop shows alone and without the cover, which its close could never take down.<br/>
    /// An app open ad alone shows without the cover too: AdMob draws it with no ground, so the game shows around it, as the format means; the rect ads (banner, MRec, native MRec, in-feed cells) leave the screen meanwhile, as an ad must not show through another.<br/>
    /// A chain whose first step is not ready shows nothing; a later step that is not ready is skipped.
    /// </summary>
    public sealed class AdChain {
        private readonly IAdChainHost                host;
        private readonly Func<AdFullScreenFormat, AdChainSkip> skip;
        private readonly List<Step>                  steps = new();
        private          AdChainSkip                 skipped;
        private          bool                        rewardedWithoutAd;
        private          bool                        ran;

        /// <param name="host">None before ads started: the chain shows nothing.</param>
        /// <param name="skip">Why a format is held back, <see cref="AdChainSkip.None"/> when it is not; such steps are left out as they are added.</param>
        internal AdChain(IAdChainHost host, Func<AdFullScreenFormat, AdChainSkip> skip) {
            this.host = host;
            this.skip = skip;
        }

        /// <summary>A step; a native format's ad closes as the page's Formats section says.</summary>
        /// <param name="placement">Reaches <see cref="AdsSdk.Displayed"/> and the mediation, which reports it with the impression where its SDK takes one.</param>
        /// <param name="onDisplayed">Called on Unity's thread once the step displays.</param>
        public AdChain Then(AdFullScreenFormat fullScreenFormat, string placement = null, Action onDisplayed = null) {
            return Then(fullScreenFormat, host?.Close(fullScreenFormat.ToFormat()) ?? default, placement, onDisplayed);
        }

        /// <summary>A step whose native ad closes as <paramref name="close"/> says; a format that is not native takes no close.</summary>
        public AdChain Then(AdFullScreenFormat fullScreenFormat, in AdCloseSettings close, string placement = null, Action onDisplayed = null) {
            var format = fullScreenFormat.ToFormat();
            var reason = skip?.Invoke(fullScreenFormat) ?? AdChainSkip.None;
            if (reason is AdChainSkip.None) {
                steps.Add(new Step(format, placement, close, onDisplayed));
                return this;
            }

            if (skipped is AdChainSkip.None) skipped = reason;

            // Suppression takes the ad away, not the reward.
            if (reason is AdChainSkip.Suppressed && format.IsRewarding()) rewardedWithoutAd = true;
            return this;
        }

        public AdChain ThenIf(bool condition, AdFullScreenFormat format, string placement = null, Action onDisplayed = null) {
            return condition ? Then(format, placement, onDisplayed) : this;
        }

        public AdChain ThenIf(bool condition, AdFullScreenFormat format, in AdCloseSettings close, string placement = null, Action onDisplayed = null) {
            return condition ? Then(format, close, placement, onDisplayed) : this;
        }

        public UniTask<AdChainResult> Run() {
            if (ran) throw new InvalidOperationException($"An {nameof(AdChain)} runs once");

            ran = true;
            if (host == null && steps.Count > 0) return UniTask.FromResult(new AdChainResult(0, rewardedWithoutAd, AdChainSkip.NotReady));

            return new Runner(host, steps, rewardedWithoutAd).Start(skipped);
        }

        /// <summary>
        /// As <see cref="Run()"/>, with a notice before the first ad. There is no notice when the first step has nothing to show.<br/>
        /// The game is paused from the notice until the last ad is gone. Before a rewarding ad the player may skip it, which shows none: <see cref="AdChainSkip.Declined"/>.
        /// </summary>
        public UniTask<AdChainResult> Run(AdBreakOptions notice) {
            if (notice == null) throw new ArgumentNullException(nameof(notice));
            var rewarding = steps.Count > 0 && steps[0].Format is AdFormat.RewardedInterstitial;
            if (steps.Count > 0 && !rewarding && steps[0].Format is not (AdFormat.Interstitial or AdFormat.NativeInterstitial)) throw new InvalidOperationException($"A notice goes before an interstitial or a rewarded interstitial, not {steps[0].Format}.");
            if (rewarding && string.IsNullOrWhiteSpace(notice.Message)) throw new ArgumentException("Say in Message what the player gets: Google requires it before a rewarded interstitial.", nameof(notice));
            if (ran || host == null || steps.Count == 0 || !IsReady(steps[0].Format)) return Run();

            return AdBreak.RunAsync(host, host.BreakNotice(notice, rewarding), Run);

            bool IsReady(AdFormat format) {
                foreach (var mediation in host.FullScreenCandidates(format)) {
                    if (mediation.IsInitialized && mediation.IsReady(format)) return true;
                }

                return false;
            }
        }

        private readonly struct Step {
            public readonly AdFormat        Format;
            public readonly string          Placement;
            public readonly AdCloseSettings Close;
            public readonly Action          OnDisplayed;

            public Step(AdFormat format, string placement, AdCloseSettings close, Action onDisplayed) {
                Format      = format;
                Placement   = placement;
                Close       = close;
                OnDisplayed = onDisplayed;
            }
        }

        private sealed class Runner {
            private readonly IAdChainHost                          host;
            private readonly List<Step>                            steps;
            private readonly IReadOnlyList<IAdMediationFullScreen>[] candidates;
            private readonly UniTaskCompletionSource<AdChainResult> completion = new();
            private readonly bool                                    rewardedWithoutAd;

            private bool usesCover;
            private bool alone;
            private int  displayed;
            private int  rewarded;
            private int  finished;

            public Runner(IAdChainHost host, List<Step> steps, bool rewardedWithoutAd) {
                this.host              = host;
                this.steps             = new List<Step>(steps);
                this.rewardedWithoutAd = rewardedWithoutAd;
                candidates             = new IReadOnlyList<IAdMediationFullScreen>[steps.Count];
            }

            /// <param name="skipped">Why the first step the rules held back was, to tell when no step is left.</param>
            public async UniTask<AdChainResult> Start(AdChainSkip skipped) {
                if (steps.Count == 0) return new AdChainResult(0, rewardedWithoutAd, skipped is AdChainSkip.None ? AdChainSkip.NoStep : skipped);

                if (!host.TryBeginFullScreen(() => Finish())) return new AdChainResult(0, rewardedWithoutAd, AdChainSkip.Busy);

                try {
                    // Completion returns to Unity's thread before either handle is disposed.
                    using var gameplayPause = IGameplayPauseHandler.EditorPause();
                    using var audioPause = IAudioPauseHandler.EditorPause();

                    if (Volatile.Read(ref finished) != 0) return await completion.Task;

                    try {
                        for (var i = 0; i < steps.Count; ++i) candidates[i] = host.FullScreenCandidates(steps[i].Format);
                        var first = FirstReady(0, follower: false);
                        if (first == null) {
                            Finish(AdChainSkip.NotReady);
                            return await completion.Task;
                        }

                        alone     = steps.Count == 1 && steps[0].Format is AdFormat.AppOpen;
                        usesCover = !alone && first.CallsBackOffLoop(steps[0].Format);
                        if (!usesCover && steps.Count > 1) {
                            Debug.LogWarning($"{nameof(AdChain)}: {first.Id} {steps[0].Format} does not call back off Unity's thread, the steps after it are dropped");
                            steps.RemoveRange(1, steps.Count - 1);
                        }

                        if (alone) host.HideRectAds();
                        if (usesCover) FullScreenCover.Show();
                        ShowStep(0, first);
                    } catch (Exception exception) {
                        Debug.LogException(exception);
                        Finish();
                    }

                    return await completion.Task;
                } finally {
                    Finish();
                }
            }

            private IAdMediationFullScreen FirstReady(int index, bool follower) {
                var format = steps[index].Format;
                foreach (var mediation in candidates[index]) {
                    if (!mediation.IsInitialized) continue;
                    if (follower && !(mediation.ShowsFromAnyThread(format) && mediation.CallsBackOffLoop(format))) continue;
                    if (!mediation.IsReady(format)) continue;

                    return mediation;
                }

                return null;
            }

            private void ShowStep(int index, IAdMediationFullScreen mediation) {
                var listener = new StepListener(this, index);
                try {
                    mediation.Show(steps[index].Format, steps[index].Placement, steps[index].Close, listener);
                } catch (Exception exception) {
                    Debug.LogException(exception);
                    listener.OnFailed(new ResultError("Show", "The mediation threw while showing: " + exception.Message + ". See the exception in the Console.", (mediation as IAdMediation)?.Id, null, exception));
                }
            }

            // Any thread: a step's end may come while Unity sleeps under the cover.
            private void Next(int index) {
                if (Volatile.Read(ref finished) != 0) return;

                for (var next = index + 1; next < steps.Count; ++next) {
                    var mediation = FirstReady(next, follower: true);
                    if (mediation != null) {
                        ShowStep(next, mediation);
                        return;
                    }

                    Debug.Log($"{nameof(AdChain)}: {steps[next].Format} not ready, skipped");
                }

                Finish();
            }

            private void Finish(AdChainSkip skip = AdChainSkip.None) {
                if (Interlocked.Exchange(ref finished, 1) != 0) return;

                try {
                    if (usesCover) FullScreenCover.Hide();
                } finally {
                    try {
                        if (alone) host.ShowRectAds();
                    } finally {
                        host.EndFullScreen();
                        var result = new AdChainResult(Volatile.Read(ref displayed), rewardedWithoutAd || Volatile.Read(ref rewarded) != 0, skip);
                        UniTask.Post(() => completion.TrySetResult(result));
                    }
                }
            }

            private sealed class StepListener : IAdShowListener {
                private readonly Runner runner;
                private readonly int    index;
                private          int    ended;

                public StepListener(Runner runner, int index) {
                    this.runner = runner;
                    this.index  = index;
                }

                public void OnDisplayed() {
                    if (Volatile.Read(ref runner.finished) != 0 || Volatile.Read(ref ended) != 0) return;

                    Interlocked.Increment(ref runner.displayed);

                    var step = runner.steps[index];
                    var host = runner.host;
                    UniTask.Post(() => {
                        host.Displayed(step.Format, step.Placement);
                        step.OnDisplayed?.Invoke();
                    });
                }

                public void OnRewarded() {
                    if (Volatile.Read(ref runner.finished) == 0 && Volatile.Read(ref ended) == 0) Volatile.Write(ref runner.rewarded, 1);
                }

                public void OnClosed() {
                    End();
                }

                public void OnFailed(ResultError error) {
                    Debug.LogWarning($"{nameof(AdChain)}: {runner.steps[index].Format} failed ({error})");
                    End();
                }

                private void End() {
                    if (Interlocked.Exchange(ref ended, 1) != 0) return;

                    try {
                        runner.Next(index);
                    } catch (Exception exception) {
                        // Whatever broke, the cover still has to come down.
                        Debug.LogException(exception);
                        runner.Finish();
                    }
                }
            }
        }
    }
}