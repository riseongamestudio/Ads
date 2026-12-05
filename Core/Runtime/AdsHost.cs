using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Consent;
using RiseOn.Utils;
using UnityEngine;
using Debug = UnityEngine.Debug;
#if ADS_SUPPORT_REMOTECONFIG
using RiseOn.Firebase.RemoteConfig;
#endif

namespace RiseOn.Ads {
    /// <summary>
    /// The mechanics behind <see cref="AdsSdk"/>: the mediations started once the consent flow allows ads, the priority lists, the covers and the threading rules they need.<br/>
    /// One per session; <see cref="AdsSdk"/> is its public face.
    /// </summary>
    internal sealed class AdsHost : IAdChainHost, IAdCollapsibleHost, IDisposable {
        private readonly AdsSettings settings;
        // Each format's mediations for the session, best first: the page's list, or what Remote Config named in its place.
        private readonly Dictionary<AdFormat, string[]> priorities = new();
        private readonly List<IAdMediation>              running    = new();
        private readonly List<IAdMediation>              started    = new();
        private readonly CancellationTokenSource        lifetime   = new();
        private readonly UniTaskCompletionSource        initialized;

        private bool isStarting;
        private bool refreshingBanner;
        private readonly Dictionary<IAdMediation, MediationContext> mediationContexts = new();
        private Vector2Int bannerViewport;
        private Rect bannerSafeArea;
        private AdScreenPosition bannerPosition;
        private bool bannerAdaptive;

        internal MediationContext BeginMediation(IAdMediation mediation) {
            var context = new MediationContext(this, mediation, settings.Formats);
            mediationContexts[mediation] = context;
            return context;
        }

        internal void FinishMediation(IAdMediation mediation, bool success) {
            if (success) started.Add(mediation);
            else {
                mediationContexts.Remove(mediation);
                started.Remove(mediation);
                standIns.Remove(mediation);
            }
            PublishBannerInset();
        }

        internal void PublishBannerInset() {
            if (refreshingBanner) return;

            float height = 0;
            if (!disposed && !AdsSdk.IsSuppressed(AdFormat.Banner) && priorities.TryGetValue(AdFormat.Banner, out var order)) {
                foreach (var id in order) {
                    var found = false;
                    foreach (var mediation in started) {
                        if (mediation.Id != id || mediation is not IAdMediationBanner) continue;
                        if (!standIns.ContainsKey(mediation) && !mediation.IsInitialized) continue;

                        if (mediationContexts.TryGetValue(mediation, out var context)) height = context.height ?? 0;
                        found = true;
                        break;
                    }
                    if (found) break;
                }
            }

            AdsSdk.SetBannerInset(new AdBannerInset(settings.Formats.Banner.Position, height));
        }

        internal void UpdateBannerViewport() {
            if (disposed) return;
            var size = new Vector2Int(UnityEngine.Device.Screen.width, UnityEngine.Device.Screen.height);
            var safe = UnityEngine.Device.Screen.safeArea;
            var banner = settings.Formats.Banner;
            if (size == bannerViewport && safe == bannerSafeArea && banner.Position == bannerPosition && banner.Adaptive == bannerAdaptive) return;

            bannerViewport = size;
            bannerSafeArea = safe;
            bannerPosition = banner.Position;
            bannerAdaptive = banner.Adaptive;
            foreach (var context in mediationContexts.Values) {
                Interlocked.Increment(ref context.revision);
                context.height = null;
            }
            refreshingBanner = true;
            try {
                foreach (var mediation in started) {
                    if (mediation is not IAdMediationBanner bannerMediation
                        || !priorities.TryGetValue(AdFormat.Banner, out var order) || Array.IndexOf(order, mediation.Id) < 0) continue;
                    try {
                        if (standIns.TryGetValue(mediation, out var standIn)) standIn.RefreshBanner();
                        else bannerMediation.RefreshBanner();
                    } catch (Exception exception) {
                        Debug.LogException(exception);
                    }
                }
            } finally {
                refreshingBanner = false;
                PublishBannerInset();
            }
        }

        // The Editor's stand-in of each started mediation, which serves its formats that are not native with the pack's placeholders.
        private readonly Dictionary<IAdMediation, EditorStandIn> standIns = new();

        // Unity's thread.
        private bool isPausedInEditor;

        private readonly object fullScreenLock = new();
        private Action stopFullScreen;
        private bool disposed;
        private int  fullScreenCount;
        private long fullScreenEndTimestamp;

        private IAdMediationBanner     shownBanner;
        private IAdMediationMRec       shownMRec;

        private IAdMediationNativeCollapsible collapsibleMediation;
        private int                          collapsibleSession;
        private bool                         collapsibleUsesCover;

        // What the game wants on screen, shown once a mediation serving it starts.
        private bool    bannerWanted;
        private bool    mRecWanted;

        // How many ads the game shows through are up; the rect ads wait for none.
        private int rectAdsHidden;
        private readonly List<NativeRectHandle> handles = new();
        private readonly List<NativeRectHandle> unbound = new();

        // Each format's last display, realtime since startup: a full-screen format's every display, the collapsible's first of each chain.
        private readonly Dictionary<AdFormat, double> lastDisplays = new();

        private DateTime pausedAt;

        public AdsHost(AdsSettings settings, UniTaskCompletionSource initialized) {
            this.settings    = settings;
            this.initialized = initialized;
            bannerViewport = new Vector2Int(UnityEngine.Device.Screen.width, UnityEngine.Device.Screen.height);
            bannerSafeArea = UnityEngine.Device.Screen.safeArea;
            bannerPosition = settings.Formats.Banner.Position;
            bannerAdaptive = settings.Formats.Banner.Adaptive;
            PublishBannerInset();

            // The page's lists from the start, for Serves before the first scene; Remote Config's replace them before any mediation starts.
            foreach (var (format, list) in settings.Priorities) priorities[format] = list == null ? Array.Empty<string>() : ToArray(list.MediationIds);

            static string[] ToArray(IReadOnlyList<string> ids) {
                var array = new string[ids.Count];
                for (var i = 0; i < ids.Count; i++) array[i] = ids[i];
                return array;
            }
        }

        public bool IsInitialized { get; private set; }

        /// <summary>The mediations starting or started; one that failed to start is left out.</summary>
        public IReadOnlyList<IAdMediation> Running => running;

        public void Dispose() {
            Action stop;
            lock (fullScreenLock) {
                if (disposed) return;
                disposed = true;
                stop = stopFullScreen;
            }

            mediationContexts.Clear();
            PublishBannerInset();
            stop?.Invoke();
            HideCollapsible();
            ConsentFlow.StateChanged -= ApplyConsent;
            lifetime.Cancel();
            lifetime.Dispose();

            foreach (var mediation in running) {
                try {
                    mediation.Dispose();
                } catch (Exception exception) {
                    Debug.LogException(exception);
                }
            }

            running.Clear();
            started.Clear();
            handles.Clear();
            unbound.Clear();
        }

        public void OnApplicationPause(bool paused) {
            foreach (var mediation in started) {
                if (mediation.IsInitialized && mediation is IAdMediationLifecycle lifecycle) lifecycle.OnApplicationPause(paused);
            }

            // Our own full-screen ad pauses the app on Android, not on iOS; neither is the player's leaving or return. Nor is a debugging
            // tool the debugger opened: coming back from it would show the app open ad.
            if (IsShowingFullScreen || AdsDebugger.IsShowing) return;

            if (paused) {
                pausedAt = DateTime.UtcNow;
                AdsSdk.RaisePlayerLeft();
                return;
            }

            if (!IsInitialized) return;

            var away = pausedAt == default ? 0 : (DateTime.UtcNow - pausedAt).TotalSeconds;
            AdsSdk.RaisePlayerReturned(away);
        }

        #region Consent and initialization

        /// <summary>
        /// Once the session's priorities are known and the consent flow allows ads, every mediation they name.<br/>
        /// Initialized when the mediations started or failed to, or when consent holds them back; they start later, once the player's choices allow ads.
        /// </summary>
        public async UniTaskVoid InitializeAsync() {
            var cancellationToken = lifetime.Token;
            try {
                // The mediations' SDKs run on Android and iOS alone: elsewhere the pack stays up and shows nothing.
                if (!Application.isEditor && Application.platform is not RuntimePlatform.Android and not RuntimePlatform.IPhonePlayer) {
                    Debug.LogError($"{nameof(AdsSdk)}: ads do not run on {Application.platform}, only on Android and iOS; nothing is shown");
                    return;
                }

                // Side by side: Remote Config fetches while the player answers the consent form.
                var resolving = ResolvePrioritiesAsync(this);
                var consent   = await ConsentFlow.WaitUntilCompleteAsync();
                await resolving;
                cancellationToken.ThrowIfCancellationRequested();
                ConsentFlow.StateChanged += ApplyConsent;

                if (consent.CanRequestAds) await StartAllAsync(consent, cancellationToken);
                else Debug.LogWarning($"{nameof(AdsSdk)}: consent does not allow ads yet; the mediations start once it does");
            } catch (OperationCanceledException) {
                return;
            } finally {
                if (!cancellationToken.IsCancellationRequested) {
                    IsInitialized = true;
                    BindUnbound();
                    initialized.TrySetResult();
                }
            }

            // Fixed before any mediation starts, so each loads the formats it serves from the start; a change published later shows from the next launch.
            static async UniTask ResolvePrioritiesAsync(AdsHost context) {
#if ADS_SUPPORT_REMOTECONFIG
                if (!context.settings.HasRemoteKeys) return;

                await RemoteConfigInit.WaitUntilCompleteAsync();
                foreach (var (format, key) in context.settings.RemoteKeys) {
                    if (key.Id == 0) continue;

                    // The page reports a key removed from Remote Config, and stops the build.
                    if (Parse(context.settings, format, ((RemoteKey) key.Id).Get<string>().Value) is { } ids) context.priorities[format] = ids;
                }
#endif
                await UniTask.CompletedTask;

#if ADS_SUPPORT_REMOTECONFIG
                static string[] Parse(AdsSettings settings, AdFormat format, string text) {
                    text = text?.Trim();
                    if (string.IsNullOrEmpty(text)) return null;
                    if (text == "off") return Array.Empty<string>();

                    var ids = new List<string>();
                    foreach (var part in text.Split(',')) {
                        var id = part.Trim();
                        if (id.Length == 0 || ids.Contains(id)) continue;

                        if (IsListed(settings, id)) ids.Add(id);
                        else Debug.LogWarning($"{nameof(AdsSdk)}: Remote Config names {id} for {format}, which the mediations list does not have; it is left out");
                    }

                    return ids.ToArray();

                    static bool IsListed(AdsSettings settings, string id) {
                        foreach (var mediation in settings.Mediations) {
                            if (mediation.Id == id) return true;
                        }

                        return false;
                    }
                }
#endif
            }
        }

        // Side by side, so that an SDK slow to start, or one that never does, holds no other back.
        private UniTask StartAllAsync(ConsentState consent, CancellationToken cancellationToken) {
            isStarting = true;
            var starts = new List<UniTask>();
            foreach (var mediation in settings.Mediations) {
                var formats = FormatsOf(priorities, mediation.Id);
                if (formats.Count > 0) starts.Add(StartAsync(this, mediation, formats, consent, cancellationToken));
            }

            return UniTask.WhenAll(starts);

            static HashSet<AdFormat> FormatsOf(Dictionary<AdFormat, string[]> priorities, string mediationId) {
                var formats = new HashSet<AdFormat>();
                foreach (var (format, ids) in priorities) {
                    if (Array.IndexOf(ids, mediationId) >= 0) formats.Add(format);
                }

                return formats;
            }

            static async UniTask StartAsync(AdsHost context, IAdMediation mediation, HashSet<AdFormat> formats, ConsentState consent, CancellationToken cancellationToken) {
                context.running.Add(mediation);
                var       mediationContext = context.BeginMediation(mediation);
                Exception failure = null;
                try {
                    mediation.ApplyConsent(consent);
                    if (Application.isEditor) {
                        // The pack's placeholders serve the rest; the SDK starts only for the native formats, which keep its own preview.
                        var native = new HashSet<AdFormat>();
                        foreach (var format in formats) {
                            if (format.IsNative()) native.Add(format);
                        }

                        if (native.Count > 0) await mediation.InitializeAsync(mediationContext, native, cancellationToken);
                    } else {
                        await mediation.InitializeAsync(mediationContext, formats, cancellationToken);
                    }
                } catch (OperationCanceledException) {
                    throw;
                } catch (Exception exception) {
                    failure = exception;
                }

                // The SDK may finish on its own thread; the lists are Unity's thread's.
                await UniTask.SwitchToMainThread(cancellationToken);
                if (failure != null) {
                    context.running.Remove(mediation);
                    context.FinishMediation(mediation, false);
                    Debug.LogError($"{nameof(AdsSdk)}: {mediation.Id} failed to start");
                    Debug.LogException(failure);
                    return;
                }

                context.FinishMediation(mediation, true);
                if (Application.isEditor) {
                    context.standIns[mediation] = new EditorStandIn(mediation, mediationContext);
                    foreach (var format in formats) {
                        if (!format.IsNative() && format.IsServedBy(mediation)) mediationContext.ReportLoaded(format);
                    }
                }

                if (Application.isEditor && formats.Contains(AdFormat.Banner)) context.standIns[mediation].RefreshBanner();
                context.PublishBannerInset();
                ShowWanted(context);

                // What the game wants on screen, on the best mediation now: one asked for before any mediation started, or
                // moved to a better one that started since. A native rect waits for the launch's mediations, then takes one started later.
                static void ShowWanted(AdsHost context) {
                    if (context.bannerWanted) context.ShowBanner();
                    if (context.mRecWanted) context.ShowMRec();
                    if (context.IsInitialized) context.BindUnbound();
                }
            }
        }

        // The player changed their choices in the privacy options form; a mediation still starting hears it too. Choices that allow ads
        // now, where the launch's did not, start the mediations.
        private void ApplyConsent(ConsentState consent) {
            foreach (var mediation in running) mediation.ApplyConsent(consent);
            if (!isStarting && consent.CanRequestAds) StartAllAsync(consent, lifetime.Token).Forget();
        }

        #endregion

        #region Priorities

        public bool Serves(AdFormat format) {
            return priorities.TryGetValue(format, out var ids) && ids.Length > 0;
        }

        private List<TMediation> Candidates<TMediation>(AdFormat format) where TMediation : class, IAdMediation {
            var result = new List<TMediation>();
            for (var index = 0; NextCandidate<TMediation>(format, ref index) is { } mediation;) result.Add(mediation);
            return result;
        }

        /// <summary>
        /// The format's next started mediation of this type, best first, from <paramref name="index"/> on; null past the last.<br/>
        /// In the Editor, a format that is not native gets the mediation's stand-in.<br/>
        /// Allocates nothing, for the ready checks a game makes every frame.
        /// </summary>
        private TMediation NextCandidate<TMediation>(AdFormat format, ref int index) where TMediation : class, IAdMediation {
            if (!priorities.TryGetValue(format, out var order)) return null;

            while (index < order.Length) {
                var id = order[index++];
                foreach (var mediation in started) {
                    if (mediation.Id != id || mediation is not TMediation typed) continue;
                    if (format is AdFormat.Banner && !standIns.ContainsKey(mediation) && !mediation.IsInitialized) continue;

                    return !format.IsNative() && standIns.TryGetValue(mediation, out var standIn) ? standIn as TMediation : typed;
                }
            }

            return null;
        }

        #endregion

        #region Full screen

        public bool IsShowingFullScreen =>
            Volatile.Read(ref fullScreenCount) > 0
         || Stopwatch.GetTimestamp() - Volatile.Read(ref fullScreenEndTimestamp) < Stopwatch.Frequency;

        public bool IsReady(AdFormat format) {
            var index = 0;
            if (format.IsFullScreen()) {
                while (NextCandidate<IAdMediationFullScreen>(format, ref index) is { } mediation) {
                    if (mediation.IsInitialized && mediation.IsReady(format)) return true;
                }

                return false;
            }

            if (format is AdFormat.NativeCollapsible) {
                while (NextCandidate<IAdMediationNativeCollapsible>(format, ref index) is { } mediation) {
                    if (mediation.IsInitialized && mediation.IsCollapsibleReady) return true;
                }

                return false;
            }

            return NextCandidate<IAdMediation>(format, ref index) != null;
        }

        IReadOnlyList<IAdMediationFullScreen> IAdChainHost.FullScreenCandidates(AdFormat format) {
            return Candidates<IAdMediationFullScreen>(format);
        }

        // Unity's thread: a chain begins from its Run.
        bool IAdChainHost.TryBeginFullScreen(Action stop) {
            lock (fullScreenLock) {
                if (disposed || fullScreenCount != 0) return false;
                fullScreenCount = 1;
                stopFullScreen = stop;
            }

            if (!Application.isEditor || isPausedInEditor) return true;

            isPausedInEditor = true;
            PauseInEditor(true);
            return true;
        }

        // Any thread: on a device the last step's close may come while Unity sleeps. The Editor's loop runs on, so its pause ends
        // through it, unless another chain began in between.
        void IAdChainHost.EndFullScreen() {
            Volatile.Write(ref fullScreenEndTimestamp, Stopwatch.GetTimestamp());
            lock (fullScreenLock) {
                fullScreenCount = 0;
                stopFullScreen = null;
            }

            if (!Application.isEditor) return;

            UniTask.Post(() => {
                if (Volatile.Read(ref fullScreenCount) != 0 || !isPausedInEditor) return;

                isPausedInEditor = false;
                PauseInEditor(false);
            });
        }

        // The game's pause, where a device would stop Unity under the ad; one failing in the game leaves the chain running.
        private static void PauseInEditor(bool paused) {
            try {
                if (paused) IEditorPauseHandler.Pause();
                else IEditorPauseHandler.Resume();
            } catch (System.Exception exception) {
                Debug.LogException(exception);
            }
        }

        void IAdChainHost.HideRectAds() {
            if (rectAdsHidden++ > 0) return;

            TakeDownBanner();
            TakeDownMRec();
            RefreshHandles();
        }

        // The close may come on the ad's thread; the views come back on Unity's, once the game runs again.
        void IAdChainHost.ShowRectAds() {
            UniTask.Post(() => {
                if (--rectAdsHidden > 0 || disposed) return;

                if (bannerWanted) ShowBanner();
                if (mRecWanted) ShowMRec();
                RefreshHandles();
            });
        }

        // Each native rect hides or comes back as its canShow now says.
        private void RefreshHandles() {
            foreach (var handle in handles.ToArray()) handle.Refresh();
        }

        AdCloseSettings IAdChainHost.Close(AdFormat format) => format switch {
            AdFormat.NativeInterstitial => settings.Formats.NativeInterstitial.Close
          , AdFormat.NativeAppOpen      => settings.Formats.NativeAppOpen.Close
          , AdFormat.NativeEndCard      => settings.Formats.NativeEndCard.Close
          , _                           => default
        };

        AdCloseSettings IAdCollapsibleHost.CollapsibleClose => settings.Formats.NativeCollapsible.Close;

        void IAdChainHost.Displayed(AdFormat format, string placement) {
            lastDisplays[format] = Time.realtimeSinceStartupAsDouble;
            AdsSdk.RaiseDisplayed(format, placement);
        }

        void IAdCollapsibleHost.Displayed(bool first) {
            if (first) lastDisplays[AdFormat.NativeCollapsible] = Time.realtimeSinceStartupAsDouble;
            AdsSdk.RaiseCollapsibleDisplayed();
        }

        public double? SecondsSinceDisplay(AdFormat format) => lastDisplays.TryGetValue(format, out var last) ? Time.realtimeSinceStartupAsDouble - last : null;

        #endregion

        #region Collapsible

        public void HideCollapsible() {
            if (collapsibleMediation == null) return;

            ++collapsibleSession;
            collapsibleMediation.HideCollapsible(slideOut: true);
            if (collapsibleUsesCover) {
                HalfScreenCover.Conceal();
                HalfScreenCover.Remove();
            }

            collapsibleMediation  = null;
            collapsibleUsesCover = false;
        }

        IReadOnlyList<IAdMediationNativeCollapsible> IAdCollapsibleHost.CollapsibleCandidates => Candidates<IAdMediationNativeCollapsible>(AdFormat.NativeCollapsible);

        int IAdCollapsibleHost.BeginCollapsible(IAdMediationNativeCollapsible mediation, bool usesCover) {
            HideCollapsible();

            collapsibleMediation  = mediation;
            collapsibleUsesCover = usesCover;
            return ++collapsibleSession;
        }

        bool IAdCollapsibleHost.IsCurrentCollapsible(int session) => session == collapsibleSession;

        void IAdCollapsibleHost.EndCollapsible(int session) {
            if (session != collapsibleSession) return;

            collapsibleMediation  = null;
            collapsibleUsesCover = false;
        }

        #endregion

        #region Banner, MRec, native in-feed, native MRec

        public void ShowBanner() {
            bannerWanted = true;
            if (rectAdsHidden > 0 || AdsSdk.IsSuppressed(AdFormat.Banner)) return;

            var mediation = First<IAdMediationBanner>(AdFormat.Banner);
            if (mediation == null) return;

            if (shownBanner != null && shownBanner != mediation) shownBanner.HideBanner();
            shownBanner = mediation;
            mediation.ShowBanner();
        }

        public void HideBanner() {
            bannerWanted = false;
            TakeDownBanner();
        }

        private void TakeDownBanner() {
            shownBanner?.HideBanner();
            shownBanner = null;
        }

        public void ShowMRec() {
            mRecWanted = true;
            if (rectAdsHidden > 0 || AdsSdk.IsSuppressed(AdFormat.MRec)) return;

            var mediation = First<IAdMediationMRec>(AdFormat.MRec);
            if (mediation == null) return;

            if (shownMRec != null && shownMRec != mediation) shownMRec.HideMRec();
            shownMRec = mediation;
            mediation.ShowMRec();
        }

        public void HideMRec() {
            mRecWanted = false;
            TakeDownMRec();
        }

        private void TakeDownMRec() {
            shownMRec?.HideMRec();
            shownMRec = null;
        }

        public NativeRectHandle CreateNativeRect(AdFormat format, Vector2Int sizePx, int roundCornerPx) {
            var handle = new NativeRectHandle(format, sizePx, roundCornerPx, () => rectAdsHidden == 0 && !AdsSdk.IsSuppressed(format), disposed => handles.Remove(disposed));
            handles.Add(handle);
            if (!TryBind(handle)) unbound.Add(handle);
            return handle;
        }

        // A format suppressed or let through again: off screen now, or back as the game wants it.
        public void ApplySuppressed(AdFormat format) {
            var on = AdsSdk.IsSuppressed(format);
            if (format is AdFormat.Banner) PublishBannerInset();
            switch (format) {
                case AdFormat.Banner when on: TakeDownBanner(); break;
                case AdFormat.Banner when bannerWanted: ShowBanner(); break;
                case AdFormat.MRec when on: TakeDownMRec(); break;
                case AdFormat.MRec when mRecWanted: ShowMRec(); break;
                case AdFormat.NativeCollapsible when on: HideCollapsible(); break;
                case AdFormat.NativeMRec or AdFormat.NativeInFeed:
                    foreach (var handle in handles.ToArray()) {
                        if (handle.Format == format) handle.Refresh();
                    }

                    break;
            }
        }

        // Not before the mediations started, so that the cell goes to the best one rather than the first to start.
        private bool TryBind(NativeRectHandle handle) {
            if (!IsInitialized) return false;

            var cell = handle.Format is AdFormat.NativeMRec
                ? First<IAdMediationNativeMRec>(handle.Format)?.CreateNativeMRec(handle.SizePx, handle.RoundCornerPx)
                : First<IAdMediationNativeInFeed>(handle.Format)?.CreateInFeed(handle.SizePx, handle.RoundCornerPx);
            if (cell == null) return false;

            handle.Bind(cell);
            return true;
        }

        private void BindUnbound() {
            unbound.RemoveAll(handle => handle.IsDisposed || TryBind(handle));
        }

        private TMediation First<TMediation>(AdFormat format) where TMediation : class, IAdMediation {
            for (var index = 0; NextCandidate<TMediation>(format, ref index) is { } mediation;) {
                if (mediation.IsInitialized) return mediation;
            }

            return null;
        }

        #endregion

        // Mediations report from their SDK's threads; the game hears on Unity's.
        internal sealed class MediationContext : IAdMediationContext {
            private readonly AdsHost owner;
            private readonly IAdMediation mediation;
            private string MediationId => mediation.Id;
            internal int revision;
            internal float? height;

            internal MediationContext(AdsHost owner, IAdMediation mediation, AdFormatSettings formats) {
                this.owner = owner;
                this.mediation = mediation;
                Formats = formats;
            }

            public void ReportBannerHeight(float? heightPx) {
                var revision = Volatile.Read(ref this.revision);
                if (PlayerLoopHelper.IsMainThread) Apply(this, revision, heightPx);
                else UniTask.Post(() => Apply(this, revision, heightPx));

                static void Apply(MediationContext context, int revision, float? height) {
                    if (context.owner.disposed || revision != context.revision
                        || !context.owner.mediationContexts.TryGetValue(context.mediation, out var current) || current != context) return;

                    if (height.HasValue && (float.IsNaN(height.Value) || float.IsInfinity(height.Value) || height.Value < 0)) {
                        Debug.LogError($"Ads: {context.MediationId} reported an invalid banner height: {height}");
                        height = null;
                    }
                    context.height = height;
                    context.owner.PublishBannerInset();
                }
            }

            public AdFormatSettings Formats { get; }

            public void ReportPaid(in AdImpression impression) {
                var copy = impression;
                UniTask.Post(() => AdsSdk.RaisePaid(copy));
            }

            public void ReportLoaded(AdFormat format) {
                UniTask.Post(() => AdsSdk.RaiseLoaded(format, MediationId));
            }

            public void ReportLoadFailed(AdFormat format, in AdError error) {
                var copy = error;
                UniTask.Post(() => AdsSdk.RaiseLoadFailed(format, MediationId, copy));
            }
        }
    }
}