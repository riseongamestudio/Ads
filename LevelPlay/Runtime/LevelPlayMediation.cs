using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using RiseOn.Core;
using Sirenix.OdinInspector;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace RiseOn.Ads.LevelPlay {
    /// <summary>
    /// Unity LevelPlay: banner, MRec (a banner of the medium rectangle size), interstitial and rewarded.<br/>
    /// LevelPlay has no consent form of its own; it reads what UMP stored and what <see cref="ApplyConsent"/> tells it.
    /// </summary>
    /// <remarks>
    /// Unity's LevelPlay API raises its ad events through Unity's player loop, which the cover under a full-screen ad stops; the interstitial and the rewarded go through the pack's own bridge to LevelPlay's native API on Android and iOS instead, whose events need no player loop, so they take the cover and join chains.
    /// </remarks>
    [Serializable, TypeRegistryItem("LevelPlay")]
    internal sealed class LevelPlayMediation
        : IAdMediationBanner
        , IMRecSlot
        , IAdMediationMRec
        , IAdMediationFullScreen
        , IAdMediationDebugger {
        float IMRecSlot.MRecHeightPx => mRecAd != null ? BannerViewport.HeightInPixels(AdMRecSettings.HeightInUnits) : 0;

        public const string MediationId = "levelplay";

        private const string LogTag = nameof(LevelPlayMediation);

        // LevelPlay opens its Test Suite only when told before Init, so the debugger's request waits on the device for the next launch.
        private const string TestSuiteKey = "RiseOn.Ads.LevelPlay.TestSuite";

        [SerializeField, PropertyOrder(-2), LabelText("App Key")]
        internal AdUnitId appKey;

#if UNITY_EDITOR
        // LevelPlay's own settings files, after the app key.
        [OnInspectorGUI, PropertyOrder(-1.5f)]
        private void DrawSdkSettings() {
            AdsEditorHooks.DrawMediation(this);
        }
#endif

        [SerializeField, AdFormatSection("Banner", nameof(banner))]
        [SectionGroup(AdFormatSectionAttribute.Group, Foldable = true, Tooltip = AdFormatSectionAttribute.GroupTooltip)]
        internal AdUnitId banner;

        [SerializeField, AdFormatSection("MRec", nameof(mRec))]
        internal AdUnitId mRec;

        [SerializeField, AdFormatSection("Interstitial", nameof(interstitial), -1)]
        internal AdUnitId interstitial;

        [SerializeField, AdFormatSection("Rewarded", nameof(rewarded), -1)]
        internal AdUnitId rewarded;

        public string Id => MediationId;
        public bool IsInitialized { get; private set; }

        private IAdMediationContext      context;
        private CancellationTokenSource lifetime;

        private LevelPlayBannerAd       bannerAd;
        private LevelPlayBannerAd       mRecAd;
        private LevelPlayFullScreenAd   interstitialAd;
        private LevelPlayFullScreenAd   rewardedAd;
        private IAdShowListener         listener;
        private bool                    rewardEarned;
        private bool                    testSuiteEnabled;

        public void ApplyConsent(in ConsentState consent) {
            // Without GDPR the TCF string UMP wrote says nothing, and a consent flag would only narrow the auction.
            if (consent.GdprApplies) LevelPlayPrivacySettings.SetGDPRConsent(consent.HasUserConsent);
            LevelPlayPrivacySettings.SetCCPA(consent.DoNotSell);
            LevelPlayPrivacySettings.SetCOPPA(consent.ChildDirected);
        }

        public async UniTask InitializeAsync(IAdMediationContext context, IReadOnlyCollection<AdFormat> formats, CancellationToken cancellationToken) {
            if (appKey.IsEmpty) {
                throw new InvalidOperationException($"{LogTag}: no app key for {Application.platform}.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (lifetime != null) throw new InvalidOperationException($"{LogTag}: initialization already started");

            this.context = context;
            lifetime     = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            var token       = lifetime.Token;
            var initialized = new UniTaskCompletionSource<bool>();
            void HandleSuccess(LevelPlayConfiguration _) => initialized.TrySetResult(true);

            void HandleFailure(LevelPlayInitError error) {
                initialized.TrySetException(new InvalidOperationException($"{LogTag}: init failed ({error.ErrorCode}: {error.ErrorMessage})"));
            }

            // No SetPauseGame: LevelPlay reads it only in Unity's own full-screen delegates, which the pack's bridge replaces. The cover
            // under every full-screen ad pauses the game instead.
            Unity.Services.LevelPlay.LevelPlay.OnInitSuccess += HandleSuccess;
            Unity.Services.LevelPlay.LevelPlay.OnInitFailed  += HandleFailure;
            testSuiteEnabled = PlayerPrefs.GetInt(TestSuiteKey, 0) is 1;
            bool succeeded;
            try {
                token.ThrowIfCancellationRequested();
                if (testSuiteEnabled) Unity.Services.LevelPlay.LevelPlay.SetMetaData("is_test_suite", "enable");
                Unity.Services.LevelPlay.LevelPlay.Init(appKey.Value);
                succeeded = await initialized.Task.AttachExternalCancellation(token);
            } finally {
                Unity.Services.LevelPlay.LevelPlay.OnInitSuccess -= HandleSuccess;
                Unity.Services.LevelPlay.LevelPlay.OnInitFailed  -= HandleFailure;
            }

            await UniTask.SwitchToMainThread(token);
            token.ThrowIfCancellationRequested();
            if (!succeeded) throw new InvalidOperationException($"{LogTag}: initialization did not succeed.");

            IsInitialized = true;
            foreach (var format in formats) StartFormat(this, format);

            static void StartFormat(LevelPlayMediation context, AdFormat format) {
                switch (format) {
                    case AdFormat.Banner:
                        if (!HasUnitId(format, context.banner)) return;

                        context.RefreshBanner();
                        break;

                    case AdFormat.MRec:
                        if (!HasUnitId(format, context.mRec)) return;

                        context.mRecAd = CreateBanner(context, format, context.mRec.Value, LevelPlayAdSize.MEDIUM_RECTANGLE, context.context.Formats.MRec.Position);
                        break;

                    case AdFormat.Interstitial:
                        if (!HasUnitId(format, context.interstitial)) return;

                        context.interstitialAd = LevelPlayFullScreenAd.Create(context.interstitial.Value, false, new FullScreenEvents(context, format));
                        context.interstitialAd.Load();
                        break;

                    case AdFormat.Rewarded:
                        if (!HasUnitId(format, context.rewarded)) return;

                        context.rewardedAd = LevelPlayFullScreenAd.Create(context.rewarded.Value, true, new FullScreenEvents(context, format));
                        context.rewardedAd.Load();
                        break;

                    case AdFormat.RewardedInterstitial:
                    case AdFormat.AppOpen:
                    case AdFormat.NativeInFeed:
                    case AdFormat.NativeMRec:
                    case AdFormat.NativeCollapsible:
                    case AdFormat.NativeInterstitial:
                    case AdFormat.NativeAppOpen:
                    case AdFormat.NativeEndCard:
                        Debug.LogError($"{LogTag}: LevelPlay does not serve {format}; take it off the priority list");
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(format), format, null);
                }

                static bool HasUnitId(AdFormat format, in AdUnitId unitId) {
                    if (!unitId.IsEmpty) return true;

                    Debug.LogError($"{LogTag}: no {format} unit id for {Application.platform}, it does not load");
                    return false;
                }


            }
        }

        static LevelPlayBannerAd CreateBanner(LevelPlayMediation context, AdFormat format, string unitId, LevelPlayAdSize size, AdScreenPosition position) {
            var config = new LevelPlayBannerAd.Config.Builder();
            config.SetSize(size);
            config.SetPosition(ToLevelPlay(position));
            config.SetDisplayOnLoad(false);
            config.SetRespectSafeArea(true);

            // A banner refreshes and retries by itself.
            var ad = new LevelPlayBannerAd(unitId, config.Build());
            ad.OnAdLoaded              += info => context.context?.ReportLoaded(new LoadedAd(format, MediationId, info.AdNetwork, info.CreativeId));
            ad.OnAdLoadFailed          += error => context.context?.ReportLoadFailed(format, Failure("Load", error.ErrorCode, error.ErrorMessage));
            ad.OnAdImpressionDataReady += data => context.ReportPaid(format, data.AdNetwork, data.MediationAdUnitId, data.Revenue ?? 0);
            ad.LoadAd();
            return ad;

            static LevelPlayBannerPosition ToLevelPlay(AdScreenPosition position) {
                switch (position) {
                    case AdScreenPosition.TopLeft:     return LevelPlayBannerPosition.TopLeft;
                    case AdScreenPosition.Top:         return LevelPlayBannerPosition.TopCenter;
                    case AdScreenPosition.TopRight:    return LevelPlayBannerPosition.TopRight;
                    case AdScreenPosition.Center:      return LevelPlayBannerPosition.Center;
                    case AdScreenPosition.BottomLeft:  return LevelPlayBannerPosition.BottomLeft;
                    case AdScreenPosition.Bottom:      return LevelPlayBannerPosition.BottomCenter;
                    case AdScreenPosition.BottomRight: return LevelPlayBannerPosition.BottomRight;
                    default:                           throw new ArgumentOutOfRangeException(nameof(position), position, null);
                }
            }
        }

        public string DebuggerName => "Test Suite";

        public void OpenDebugger(Action<string> done) {
            if (!testSuiteEnabled) {
                PlayerPrefs.SetInt(TestSuiteKey, 1);
                PlayerPrefs.Save();
                done("The Test Suite turns on at the next launch: close the app fully and open it again");
                return;
            }

            if (!IsInitialized) {
                done("LevelPlay has not started");
                return;
            }

            Unity.Services.LevelPlay.LevelPlay.LaunchTestSuite();
            done(null);
        }

        public void Dispose() {
            lifetime?.Cancel();
            lifetime?.Dispose();
            lifetime = null;
            bannerShown = false;

            bannerAd?.DestroyAd();
            mRecAd?.DestroyAd();
            interstitialAd?.Destroy();
            rewardedAd?.Destroy();
            bannerAd       = null;
            mRecAd         = null;
            interstitialAd = null;
            rewardedAd     = null;
            IsInitialized  = false;
        }

        // ---- Banner, MRec

        private bool bannerShown;

        public void RefreshBanner() {
            bannerAd?.DestroyAd();
            bannerAd = null;
            context.ReportBannerHeight(null);
            if (!IsInitialized || banner.IsEmpty) return;

            var settings = context.Formats.Banner;
            var scale = BannerViewport.PixelsPerUnit;
            var size = settings.Adaptive ? LevelPlayAdSize.CreateAdaptiveAdSize(BannerViewport.SafeWidth(scale)) : LevelPlayAdSize.BANNER;
            if (size == null || size.Height <= 0) throw new InvalidOperationException("LevelPlay: the native banner slot has no height");

            context.ReportBannerHeight(BannerViewport.HeightInPixels(size.Height));
            bannerAd = CreateBanner(this, AdFormat.Banner, banner.Value, size, settings.Position);
            if (bannerShown) bannerAd.ShowAd();
        }

        public void ShowBanner() {
            bannerShown = true;
            bannerAd?.ShowAd();
        }

        public void HideBanner() {
            bannerShown = false;
            bannerAd?.HideAd();
        }
        public void ShowMRec()   => mRecAd?.ShowAd();
        public void HideMRec()   => mRecAd?.HideAd();

        // ---- Full screen

        public bool Supports(AdFormat format) => format is AdFormat.Interstitial or AdFormat.Rewarded;

        public bool IsReady(AdFormat format) => Ad(format)?.IsReady() == true;

        // The pack's bridge: every event off Unity's player loop, and the show from any thread.
        public bool CallsBackOffLoop(AdFormat format)   => Ad(format) != null;
        public bool ShowsFromAnyThread(AdFormat format) => Ad(format) != null;

        private LevelPlayFullScreenAd Ad(AdFormat format) => format switch {
            AdFormat.Interstitial => interstitialAd
          , AdFormat.Rewarded     => rewardedAd
          , _                     => null
        };

        public void Show(AdFormat format, string placement, in AdCloseSettings close, IAdShowListener showListener) {
            if (!IsReady(format)) {
                showListener.OnFailed(new ResultError("Show", $"{format} is not ready. Check AdsSdk.CanShow before showing.", MediationId));
                return;
            }

            listener     = showListener;
            rewardEarned = false;

            // Not to the SDK: a LevelPlay placement is one set up on its dashboard, with its own capping, and the game's names are not.
            lock (showPlacements) showPlacements[format] = placement;
            Ad(format).Show(null);
        }

        // ---- Full-screen events: off Unity's player loop, through the pack's bridge

        // One per ad, so an event knows its format and its ad.
        private sealed class FullScreenEvents : ILevelPlayFullScreenEvents {
            private readonly LevelPlayMediation mediation;
            private readonly AdFormat           format;
            private          int                attempt;

            public FullScreenEvents(LevelPlayMediation mediation, AdFormat format) {
                this.mediation = mediation;
                this.format    = format;
            }

            private LevelPlayFullScreenAd Ad => mediation.Ad(format);

            public void OnLoaded(string network, string adId) {
                attempt = 0;
                mediation.context?.ReportLoaded(new LoadedAd(format, MediationId, network, adId));
            }

            public void OnLoadFailed(int code, string message) {
                mediation.context?.ReportLoadFailed(format, Failure("Load", code, message));

                // 2, 4, 8... up to 32 seconds, timed on Unity's loop.
                attempt = Math.Min(attempt + 1, 5);
                var seconds = 1 << attempt;
                UniTask.Post(() => RetryAsync(mediation, seconds, () => Ad?.Load()).Forget());

                static async UniTaskVoid RetryAsync(LevelPlayMediation context, int seconds, Action load) {
                    var token = context.lifetime?.Token ?? CancellationToken.None;
                    if (token.IsCancellationRequested) return;

                    await UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.Realtime, PlayerLoopTiming.Update, token).SuppressCancellationThrow();
                    if (token.IsCancellationRequested) return;

                    load();
                }
            }

            public void OnDisplayed() => mediation.listener?.OnDisplayed();
            public void OnDisplayFailed(int code, string message) => mediation.HandleDisplayFailed(Failure("Show", code, message), () => Ad?.Load());
            public void OnRewarded() => mediation.HandleRewarded();
            public void OnClosed() => mediation.HandleClosed(() => Ad?.Load());
            public void OnPaid(string adNetwork, string adUnitId, double revenue) => mediation.ReportPaid(format, adNetwork, adUnitId, revenue);
        }

        private void HandleRewarded() {
            if (rewardEarned) return;

            rewardEarned = true;
            listener?.OnRewarded();
        }

        private static ResultError Failure(string operation, int code, string message) {
            return new(operation, string.IsNullOrWhiteSpace(message) ? "The ad failed with no message; look the vendor code up." : message, MediationId, code.ToString());
        }

        private void HandleDisplayFailed(ResultError error, Action load) {
            var ended = listener;
            listener = null;
            ended?.OnFailed(error);
            load();
        }

        // The pack's bridge holds a close back for a late reward itself.
        private void HandleClosed(Action load) {
            load();

            var ended = listener;
            listener = null;
            ended?.OnClosed();
        }

        private void ReportPaid(AdFormat format, string adNetwork, string adUnitId, double revenue) {
            // LevelPlay reports revenue in US dollars.
            context?.ReportPaid(new AdImpression(format, MediationId, adNetwork, adUnitId, revenue, "USD", PlacementOf(this, format)));

            static string PlacementOf(LevelPlayMediation context, AdFormat format) {
                if (!format.IsFullScreen()) return null;

                lock (context.showPlacements) return context.showPlacements.TryGetValue(format, out var placement) ? placement : null;
            }
        }

        // Each full-screen format's last show's placement; the paid event comes on the bridge's thread.
        private readonly Dictionary<AdFormat, string> showPlacements = new();

    }
}