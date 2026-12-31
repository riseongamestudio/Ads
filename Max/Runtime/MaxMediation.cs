using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using RiseOn.Core;
using Sirenix.OdinInspector;
using UnityEngine;

namespace RiseOn.Ads.Max {
    /// <summary>
    /// AppLovin MAX: banner, MRec, interstitial, rewarded and app open.<br/>
    /// The SDK key and the AdMob app ids live in the AppLovin settings file, drawn here; MAX's own consent flow stays off, the consent flow of com.riseon.consent runs instead.
    /// </summary>
    [Serializable, TypeRegistryItem("MAX")]
    internal sealed class MaxMediation
        : IAdMediationBanner
        , IMRecSlot
        , IAdMediationMRec
        , IAdMediationFullScreen
        , IAdMediationDebugger {
        float IMRecSlot.MRecHeightPx => mRecId != null ? SlotHeight(AdMRecSettings.HeightInUnits, BannerViewport.PixelsPerUnit) : 0;

        public const string MediationId = "max";

        private const string LogTag = nameof(MaxMediation);

        [SerializeField, AdFormatSection("Banner", nameof(banner))]
        [SectionGroup(AdFormatSectionAttribute.Group, Foldable = true, Tooltip = AdFormatSectionAttribute.GroupTooltip)]
        internal AdUnitId banner;

        [SerializeField, AdFormatSection("MRec", nameof(mRec))]
        internal AdUnitId mRec;

        [SerializeField, AdFormatSection("Interstitial", nameof(interstitial), -1)]
        internal AdUnitId interstitial;

        [SerializeField, AdFormatSection("Rewarded", nameof(rewarded), -1)]
        internal AdUnitId rewarded;

        [SerializeField, AdFormatSection("App Open", nameof(appOpen), -1)]
        internal AdUnitId appOpen;

        public string Id => MediationId;
        public bool IsInitialized { get; private set; }

        private IAdMediationContext                    context;
        private CancellationTokenSource               lifetime;
        private string                                bannerId;
        private string                                mRecId;
        private Dictionary<AdFormat, FullScreenUnit> fullScreenUnits;
        private bool                                  childDirected;

#if UNITY_EDITOR
        [OnInspectorGUI, PropertyOrder(-10)]
        private void DrawSdkSettings() {
            AdsEditorHooks.DrawMediation(this);
        }
#endif

        public void ApplyConsent(in ConsentState consent) {
            childDirected = consent.ChildDirected;
            MaxSdk.SetHasUserConsent(consent.HasUserConsent);
            MaxSdk.SetDoNotSell(consent.DoNotSell);
        }

        public async UniTask InitializeAsync(IAdMediationContext context, IReadOnlyCollection<AdFormat> formats, CancellationToken cancellationToken) {
            // AppLovin's privacy terms: the SDK may not be initialized at all for a child.
            if (childDirected) throw new InvalidOperationException($"{LogTag}: AppLovin may not run in a game for children (Child Directed in Project Settings > RiseOn > Consent)");

            this.context = context;
            lifetime     = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            // Events off Unity's thread: a chain needs the close callbacks while the cover keeps Unity paused.
            MaxSdk.InvokeEventsOnUnityMainThread = false;

            var initialized = new UniTaskCompletionSource();
            void HandleInitialized(MaxSdkBase.SdkConfiguration _) => initialized.TrySetResult();

            MaxSdkCallbacks.OnSdkInitializedEvent += HandleInitialized;
            try {
                MaxSdk.InitializeSdk();
                await initialized.Task.AttachExternalCancellation(cancellationToken);
            } finally {
                MaxSdkCallbacks.OnSdkInitializedEvent -= HandleInitialized;
            }

            await UniTask.SwitchToMainThread(cancellationToken);

            Subscribe(this);
            IsInitialized = true;
            foreach (var format in formats) StartFormat(this, format);

            static void StartFormat(MaxMediation context, AdFormat format) {
                switch (format) {
                    case AdFormat.Banner:
                        if (!HasUnitId(format, context.banner)) return;

                        context.bannerId = context.banner.Value;
                        context.RefreshBanner();
                        break;

                    case AdFormat.MRec:
                        if (!HasUnitId(format, context.mRec)) return;

                        context.mRecId = context.mRec.Value;
                        MaxSdk.CreateMRec(context.mRecId, new MaxSdkBase.AdViewConfiguration(ToMax(context.context.Formats.MRec.Position)));
                        MaxSdk.HideMRec(context.mRecId);
                        break;

                    case AdFormat.Interstitial:
                        StartFullScreen(context, format, context.interstitial);
                        break;

                    case AdFormat.Rewarded:
                        StartFullScreen(context, format, context.rewarded);
                        break;

                    case AdFormat.AppOpen:
                        StartFullScreen(context, format, context.appOpen);
                        break;

                    case AdFormat.RewardedInterstitial:
                    case AdFormat.NativeInFeed:
                    case AdFormat.NativeMRec:
                    case AdFormat.NativeCollapsible:
                    case AdFormat.NativeInterstitial:
                    case AdFormat.NativeAppOpen:
                    case AdFormat.NativeEndCard:
                        Debug.LogError($"{LogTag}: MAX does not serve {format}; take it off the priority list");
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(format), format, null);
                }

                static void StartFullScreen(MaxMediation context, AdFormat format, in AdUnitId unitId) {
                    if (!HasUnitId(format, unitId)) return;

                    context.fullScreenUnits ??= new Dictionary<AdFormat, FullScreenUnit>();
                    context.fullScreenUnits[format] = new FullScreenUnit(format, unitId.Value);
                    context.Load(format);
                }


            }

            static void Subscribe(MaxMediation context) {
                MaxSdkCallbacks.Banner.OnAdLoadedEvent += context.HandleBannerLoaded;
                MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += context.HandleBannerLoadFailed;
                MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += context.HandleBannerPaid;
                MaxSdkCallbacks.MRec.OnAdLoadedEvent += context.HandleMRecLoaded;
                MaxSdkCallbacks.MRec.OnAdLoadFailedEvent += context.HandleMRecLoadFailed;
                MaxSdkCallbacks.MRec.OnAdRevenuePaidEvent   += context.HandleMRecPaid;

                MaxSdkCallbacks.Interstitial.OnAdLoadedEvent        += context.HandleLoaded;
                MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent    += context.HandleLoadFailed;
                MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent     += context.HandleDisplayed;
                MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += context.HandleDisplayFailed;
                MaxSdkCallbacks.Interstitial.OnAdHiddenEvent        += context.HandleHidden;
                MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent   += context.HandleFullScreenPaid;

                MaxSdkCallbacks.Rewarded.OnAdLoadedEvent         += context.HandleLoaded;
                MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent     += context.HandleLoadFailed;
                MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent      += context.HandleDisplayed;
                MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent  += context.HandleDisplayFailed;
                MaxSdkCallbacks.Rewarded.OnAdHiddenEvent         += context.HandleHidden;
                MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent    += context.HandleFullScreenPaid;
                MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += context.HandleRewarded;

                MaxSdkCallbacks.AppOpen.OnAdLoadedEvent        += context.HandleLoaded;
                MaxSdkCallbacks.AppOpen.OnAdLoadFailedEvent    += context.HandleLoadFailed;
                MaxSdkCallbacks.AppOpen.OnAdDisplayedEvent     += context.HandleDisplayed;
                MaxSdkCallbacks.AppOpen.OnAdDisplayFailedEvent += context.HandleDisplayFailed;
                MaxSdkCallbacks.AppOpen.OnAdHiddenEvent        += context.HandleHidden;
                MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent   += context.HandleFullScreenPaid;
            }
        }

        public string DebuggerName => "Mediation Debugger";

        public void OpenDebugger(Action<string> done) {
            if (!IsInitialized) {
                done("MAX has not started");
                return;
            }

            MaxSdk.ShowMediationDebugger();
            done(null);
        }

        public void Dispose() {
            lifetime?.Cancel();
            lifetime?.Dispose();
            lifetime = null;
            bannerShown = false;

            if (!IsInitialized) return;

            Unsubscribe(this);
            if (bannerId != null) MaxSdk.DestroyBanner(bannerId);
            if (mRecId != null) MaxSdk.DestroyMRec(mRecId);
            bannerCreated   = false;
            bannerId        = null;
            mRecId          = null;
            fullScreenUnits = null;
            IsInitialized   = false;

            static void Unsubscribe(MaxMediation context) {
                MaxSdkCallbacks.Banner.OnAdLoadedEvent -= context.HandleBannerLoaded;
                MaxSdkCallbacks.Banner.OnAdLoadFailedEvent -= context.HandleBannerLoadFailed;
                MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent -= context.HandleBannerPaid;
                MaxSdkCallbacks.MRec.OnAdLoadedEvent -= context.HandleMRecLoaded;
                MaxSdkCallbacks.MRec.OnAdLoadFailedEvent -= context.HandleMRecLoadFailed;
                MaxSdkCallbacks.MRec.OnAdRevenuePaidEvent   -= context.HandleMRecPaid;

                MaxSdkCallbacks.Interstitial.OnAdLoadedEvent        -= context.HandleLoaded;
                MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent    -= context.HandleLoadFailed;
                MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent     -= context.HandleDisplayed;
                MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent -= context.HandleDisplayFailed;
                MaxSdkCallbacks.Interstitial.OnAdHiddenEvent        -= context.HandleHidden;
                MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent   -= context.HandleFullScreenPaid;

                MaxSdkCallbacks.Rewarded.OnAdLoadedEvent         -= context.HandleLoaded;
                MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent     -= context.HandleLoadFailed;
                MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent      -= context.HandleDisplayed;
                MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent  -= context.HandleDisplayFailed;
                MaxSdkCallbacks.Rewarded.OnAdHiddenEvent         -= context.HandleHidden;
                MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent    -= context.HandleFullScreenPaid;
                MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent -= context.HandleRewarded;

                MaxSdkCallbacks.AppOpen.OnAdLoadedEvent        -= context.HandleLoaded;
                MaxSdkCallbacks.AppOpen.OnAdLoadFailedEvent    -= context.HandleLoadFailed;
                MaxSdkCallbacks.AppOpen.OnAdDisplayedEvent     -= context.HandleDisplayed;
                MaxSdkCallbacks.AppOpen.OnAdDisplayFailedEvent -= context.HandleDisplayFailed;
                MaxSdkCallbacks.AppOpen.OnAdHiddenEvent        -= context.HandleHidden;
                MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent   -= context.HandleFullScreenPaid;
            }
        }

        private static bool HasUnitId(AdFormat format, in AdUnitId unitId) {
            if (!unitId.IsEmpty) return true;

            Debug.LogError($"{LogTag}: no {format} unit id for {Application.platform}, it does not load");
            return false;
        }

        // ---- Banner, MRec

        private bool bannerShown;
        private bool bannerCreated;

        private static MaxSdkBase.AdViewPosition ToMax(AdScreenPosition position) {
            switch (position) {
                case AdScreenPosition.TopLeft:     return MaxSdkBase.AdViewPosition.TopLeft;
                case AdScreenPosition.Top:         return MaxSdkBase.AdViewPosition.TopCenter;
                case AdScreenPosition.TopRight:    return MaxSdkBase.AdViewPosition.TopRight;
                case AdScreenPosition.Center:      return MaxSdkBase.AdViewPosition.Centered;
                case AdScreenPosition.BottomLeft:  return MaxSdkBase.AdViewPosition.BottomLeft;
                case AdScreenPosition.Bottom:      return MaxSdkBase.AdViewPosition.BottomCenter;
                case AdScreenPosition.BottomRight: return MaxSdkBase.AdViewPosition.BottomRight;
                default:                           throw new ArgumentOutOfRangeException(nameof(position), position, null);
            }
        }

        private static float SlotHeight(float height, float scale) {
            if (Application.platform is not RuntimePlatform.Android) return height * scale;
            // AppLovin 13.6.4 dpToPx truncates the native view's pixel bounds.
            var density = MaxSdkUtils.GetScreenDensity();
            return Mathf.Floor(height * density) / density * scale;
        }

        public void RefreshBanner() {
            context.ReportBannerHeight(null);
            if (bannerId == null) return;

            var settings = context.Formats.Banner;
            var scale = BannerViewport.PixelsPerUnit;
            var tablet = MaxSdkUtils.IsTablet();
            var width = settings.Adaptive ? BannerViewport.SafeWidth(scale) : tablet ? 728 : 320;
            var height = settings.Adaptive ? MaxSdkUtils.GetAdaptiveBannerHeight(width) : tablet ? 90 : 50;
            if (height <= 0) throw new InvalidOperationException("MAX: the native banner slot has no height");

            context.ReportBannerHeight(SlotHeight(height, scale));
            if (bannerCreated) MaxSdk.DestroyBanner(bannerId);
            MaxSdk.SetBannerWidth(bannerId, width);
            MaxSdk.CreateBanner(bannerId, new MaxSdkBase.AdViewConfiguration(ToMax(settings.Position)) { IsAdaptive = settings.Adaptive });
            bannerCreated = true;
            if (bannerShown) MaxSdk.ShowBanner(bannerId);
            else MaxSdk.HideBanner(bannerId);
        }

        public void ShowBanner() {
            bannerShown = true;
            if (bannerId != null) MaxSdk.ShowBanner(bannerId);
        }

        public void HideBanner() {
            bannerShown = false;
            if (bannerId != null) MaxSdk.HideBanner(bannerId);
        }

        public void ShowMRec() {
            if (mRecId != null) MaxSdk.ShowMRec(mRecId);
        }

        public void HideMRec() {
            if (mRecId != null) MaxSdk.HideMRec(mRecId);
        }

        // ---- Full screen

        public bool Supports(AdFormat format) {
            return format is AdFormat.Interstitial or AdFormat.Rewarded or AdFormat.AppOpen;
        }

        public bool IsReady(AdFormat format) {
            var unit = UnitOf(format);
            if (unit == null) return false;

            switch (format) {
                case AdFormat.Interstitial: return MaxSdk.IsInterstitialReady(unit.UnitId);
                case AdFormat.Rewarded:     return MaxSdk.IsRewardedAdReady(unit.UnitId);
                case AdFormat.AppOpen:      return MaxSdk.IsAppOpenAdReady(unit.UnitId);
                default:                    return false;
            }
        }

        // The SDK's events stay on its own thread (InvokeEventsOnUnityMainThread is off).
        public bool CallsBackOffLoop(AdFormat format) => true;

        // MAX documents its calls for Unity's thread only.
        public bool ShowsFromAnyThread(AdFormat format) => false;

        public void Show(AdFormat format, string placement, in AdCloseSettings close, IAdShowListener listener) {
            var unit = UnitOf(format);
            if (unit == null || !IsReady(format)) {
                listener.OnFailed(new ResultError("Show", $"{format} is not ready. Check AdsSdk.CanShow before showing.", MediationId));
                return;
            }

            Volatile.Write(ref unit.Listener, listener);
            switch (format) {
                case AdFormat.Interstitial:
                    MaxSdk.ShowInterstitial(unit.UnitId, placement);
                    break;

                case AdFormat.Rewarded:
                    MaxSdk.ShowRewardedAd(unit.UnitId, placement);
                    break;

                case AdFormat.AppOpen:
                    MaxSdk.ShowAppOpenAd(unit.UnitId, placement);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(format), format, null);
            }
        }

        private FullScreenUnit UnitOf(AdFormat format) {
            return fullScreenUnits != null && fullScreenUnits.TryGetValue(format, out var unit) ? unit : null;
        }

        private FullScreenUnit UnitOf(string unitId) {
            if (fullScreenUnits == null) return null;

            foreach (var unit in fullScreenUnits.Values) {
                if (unit.UnitId == unitId) return unit;
            }

            return null;
        }

        private void Load(AdFormat format) {
            var unit = UnitOf(format);
            if (unit == null) return;

            switch (format) {
                case AdFormat.Interstitial:
                    MaxSdk.LoadInterstitial(unit.UnitId);
                    break;

                case AdFormat.Rewarded:
                    MaxSdk.LoadRewardedAd(unit.UnitId);
                    break;

                case AdFormat.AppOpen:
                    MaxSdk.LoadAppOpenAd(unit.UnitId);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(format), format, null);
            }
        }

        private sealed class FullScreenUnit {
            public readonly AdFormat        Format;
            public readonly string          UnitId;
            public          IAdShowListener Listener;
            public          int             Attempt;

            public FullScreenUnit(AdFormat format, string unitId) {
                Format = format;
                UnitId = unitId;
            }
        }

        // ---- Events, on the SDK's thread

        private void HandleBannerLoaded(string unitId, MaxSdkBase.AdInfo info) => context?.ReportLoaded(new LoadedAd(AdFormat.Banner, MediationId, info.NetworkName, info.CreativeIdentifier));
        private void HandleMRecLoaded(string unitId, MaxSdkBase.AdInfo info) => context?.ReportLoaded(new LoadedAd(AdFormat.MRec, MediationId, info.NetworkName, info.CreativeIdentifier));
        private static ResultError Failure(string operation, MaxSdkBase.ErrorInfo error) {
            return new(operation, string.IsNullOrWhiteSpace(error.Message) ? "The ad failed with no message; look the vendor code up." : error.Message, MediationId, ((int) error.Code).ToString());
        }

        private void HandleBannerLoadFailed(string unitId, MaxSdkBase.ErrorInfo error) => context?.ReportLoadFailed(AdFormat.Banner, Failure("Load", error));
        private void HandleMRecLoadFailed(string unitId, MaxSdkBase.ErrorInfo error) => context?.ReportLoadFailed(AdFormat.MRec, Failure("Load", error));

        private void HandleBannerPaid(string unitId, MaxSdkBase.AdInfo info) => ReportPaid(AdFormat.Banner, info);
        private void HandleMRecPaid(string unitId, MaxSdkBase.AdInfo info)   => ReportPaid(AdFormat.MRec, info);

        private void HandleFullScreenPaid(string unitId, MaxSdkBase.AdInfo info) {
            var unit = UnitOf(unitId);
            if (unit != null) ReportPaid(unit.Format, info);
        }

        private void HandleLoaded(string unitId, MaxSdkBase.AdInfo info) {
            var unit = UnitOf(unitId);
            if (unit == null) return;

            unit.Attempt = 0;
            context?.ReportLoaded(new LoadedAd(unit.Format, MediationId, info.NetworkName, info.CreativeIdentifier));
        }

        private void HandleLoadFailed(string unitId, MaxSdkBase.ErrorInfo error) {
            var unit = UnitOf(unitId);
            if (unit == null) return;

            context?.ReportLoadFailed(unit.Format, Failure("Load", error));

            // 2, 4, 8... up to 32 seconds, as AppLovin recommends.
            unit.Attempt = Math.Min(unit.Attempt + 1, 5);
            UniTask.Post(() => RetryAsync(this, unit.Format, 1 << unit.Attempt).Forget());

            static async UniTaskVoid RetryAsync(MaxMediation context, AdFormat format, int seconds) {
                var token = context.lifetime?.Token ?? CancellationToken.None;
                if (token.IsCancellationRequested) return;

                await UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.Realtime, PlayerLoopTiming.Update, token).SuppressCancellationThrow();
                if (token.IsCancellationRequested) return;

                context.Load(format);
            }
        }

        private void HandleDisplayed(string unitId, MaxSdkBase.AdInfo info) {
            var unit = UnitOf(unitId);
            if (unit != null) Volatile.Read(ref unit.Listener)?.OnDisplayed();
        }

        private void HandleRewarded(string unitId, MaxSdkBase.Reward reward, MaxSdkBase.AdInfo info) {
            var unit = UnitOf(unitId);
            if (unit != null) Volatile.Read(ref unit.Listener)?.OnRewarded();
        }

        private void HandleDisplayFailed(string unitId, MaxSdkBase.ErrorInfo error, MaxSdkBase.AdInfo info) {
            var unit = UnitOf(unitId);
            if (unit == null) return;

            Interlocked.Exchange(ref unit.Listener, null)?.OnFailed(Failure("Show", error));
            UniTask.Post(() => Load(unit.Format));
        }

        private void HandleHidden(string unitId, MaxSdkBase.AdInfo info) {
            var unit = UnitOf(unitId);
            if (unit == null) return;

            Interlocked.Exchange(ref unit.Listener, null)?.OnClosed();
            UniTask.Post(() => Load(unit.Format));
        }

        private void ReportPaid(AdFormat format, MaxSdkBase.AdInfo info) {
            // MAX reports revenue in US dollars.
            // MAX hands back the placement its show took; an empty one is none.
            var placement = string.IsNullOrEmpty(info.Placement) ? null : info.Placement;
            context?.ReportPaid(new AdImpression(format, MediationId, info.NetworkName, info.AdUnitIdentifier, info.Revenue, "USD", placement));
        }
    }
}