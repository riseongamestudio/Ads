using RiseOn.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Consent;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>
    /// The Ads pack, as a mediation SDK's own API: started by AdsSdk.Boot after ConsentSdk.Boot, it initializes the configured mediations, and shows what it is asked to with no rule of its own.<br/>
    /// The game's rules, such as remove-ads or pacing, are the game's, in its <see cref="IAdsManager"/> class or anywhere; <see cref="AdPacing"/>, <see cref="AdCollapsiblePlan.Pick"/> and <see cref="SetSuppressed"/> are tools for them.<br/>
    /// Unity's thread only; every event comes on it.
    /// </summary>
    public static class AdsSdk {
        private const string LaunchesKey = "RiseOn.Ads.Launches";

        private static AdsHost host;
        internal static readonly AdsBootStep boot = new();
        private static GameObject lifecycle;
        private static bool unsupportedLogged;

        /// <summary>The Background startup step; requires ConsentSdk.Boot.</summary>
        public static BootStep Boot => boot;
        private static bool launched;
        private static Type managerType;
        private static Func<IAdsManager> createManager;
        private static bool managerConflict;

        // Asked for before the host was ready.
        private static bool bannerWanted;
        private static bool mRecWanted;

        // Here rather than on the host, so that the game may set it before the pack starts.
        private static readonly HashSet<AdFormat> suppressed = new();

        #region State

        /// <summary>
        /// At least one configured mediation initialized through AdsSdk.Boot; false for skipped, failed, and unsupported startup.<br/>
        /// Show calls wait for Boot by themselves.
        /// </summary>
        public static bool IsReady => host is { IsInitialized: true };

        /// <summary>The mediations starting or started, for <see cref="AdsDebugger"/>.</summary>
        internal static IReadOnlyList<IAdMediation> RunningMediations => host != null ? host.Running : Array.Empty<IAdMediation>();

        /// <summary>A full-screen ad or chain currently owns the screen.</summary>
        public static bool IsShowingFullScreen => host is { IsShowingFullScreen: true };

        /// <summary>
        /// The format's priority list names a mediation on this platform, so it is not off: the page's list until Remote Config fetched, then the one a key named in its place; whether the mediation started does not count.<br/>
        /// For the game's own choices, such as hiding a button of a format no mediation serves; false before <see cref="IsReady"/>.
        /// </summary>
        public static bool Serves(AdFormat format) => Defined(format) is var defined && IsReady && host.Serves(defined);

        /// <summary>This launch of the game on the device, 1 for the first, counted by the pack.</summary>
        public static int Launches { get; private set; }

        /// <summary>
        /// Seconds since the format last displayed, from any chain; for the native collapsible, since the first ad of its last chain; none before its first.<br/>
        /// What <see cref="AdPacing"/> counts from.
        /// </summary>
        public static double? SecondsSinceDisplay(AdFormat format) => Defined(format) is var defined && IsReady ? host.SecondsSinceDisplay(defined) : null;

        #endregion

        #region Events

        private static AdBannerInset bannerInset = new(AdScreenPosition.Bottom, 0);
        private static Action<AdBannerInset> bannerInsetChanged;

        /// <summary>Receives the current snapshot immediately on subscription, then each change, on Unity's thread. Subscribe on Unity's thread.</summary>
        public static event Action<AdBannerInset> BannerInsetChanged {
            add {
                bannerInsetChanged += value;
                Raise(value, handler => handler(bannerInset));
            }
            remove { bannerInsetChanged -= value; }
        }

        internal static void SetBannerInset(AdBannerInset value) {
            if (bannerInset.Equals(value)) return;

            bannerInset = value;
            Raise(bannerInsetChanged, handler => handler(value));
        }

        private static AdMRecInset mRecInset = new(AdScreenPosition.Bottom, 0);
        private static Action<AdMRecInset> mRecInsetChanged;

        /// <summary>Receives the current snapshot immediately on subscription, then each change, on Unity's thread. Subscribe on Unity's thread.</summary>
        public static event Action<AdMRecInset> MRecInsetChanged {
            add {
                mRecInsetChanged += value;
                Raise(value, handler => handler(mRecInset));
            }
            remove { mRecInsetChanged -= value; }
        }

        internal static void SetMRecInset(AdMRecInset value) {
            if (mRecInset.Equals(value)) return;

            mRecInset = value;
            Raise(mRecInsetChanged, handler => handler(value));
        }



        /// <summary>Every impression's revenue, from every mediation and format. The analytics pack logs it from here when installed.</summary>
        public static event Action<AdImpression> Paid;

        /// <summary>A full-screen ad is on screen, from any chain; the placement as passed to its show.</summary>
        public static event Action<AdFullScreenFormat, string> Displayed;

        /// <summary>A native collapsible ad slid in or swapped in, from any collapsible chain.</summary>
        public static event Action CollapsibleDisplayed;

        /// <summary>A mediation, by id, loaded an ad of the format.</summary>
        public static event Action<AdFormat, string> Loaded;

        /// <summary>A mediation, by id, failed to load an ad of the format; the error carries the id and the SDK's own code.</summary>
        public static event Action<AdFormat, string, ResultError> LoadFailed;

        /// <summary>The player left the game; one of the pack's own full-screen ads taking the screen, or any pause while <see cref="AdsDebugger"/> shows, is not that.</summary>
        public static event Action PlayerLeft;

        /// <summary>The player came back after <see cref="PlayerLeft"/>, with the seconds away; comes once <see cref="IsReady"/> only.</summary>
        public static event Action<double> PlayerReturned;

        /// <summary>A matched Unity pause and resume, including pauses that never put the app in the background. Excludes the pack's own full-screen ads and debugger.</summary>
        public static event Action<double> UnityResumed;

        #endregion

        #region Full screen

        /// <summary>A started mediation in the format's list has an ad loaded, and the format is not suppressed; false before <see cref="IsReady"/>.</summary>
        public static bool CanShow(AdFullScreenFormat format) {
            var shown = format.ToFormat();
            return IsReady && !IsSuppressed(shown) && host.IsReady(shown);
        }

        /// <summary>
        /// One full-screen ad: a chain of one step; a native format's ad closes as the page's Formats section says. <paramref name="placement"/> reaches <see cref="Displayed"/> and the mediation, which reports it with the impression where its SDK takes one.<br/>
        /// It never waits for an ad: before <see cref="IsReady"/>, as with no ad loaded, it shows nothing at once, with <see cref="AdChainSkip.NotReady"/>.
        /// </summary>
        public static UniTask<AdChainResult> ShowAsync(AdFullScreenFormat format, string placement = null, Action onDisplayed = null) {
            return Chain().Then(format, placement, onDisplayed).Run();
        }

        /// <summary>As <see cref="ShowAsync(AdFullScreenFormat, string, Action)"/>, a native format's ad closing as <paramref name="close"/> says.</summary>
        public static UniTask<AdChainResult> ShowAsync(AdFullScreenFormat format, in AdCloseSettings close, string placement = null, Action onDisplayed = null) {
            return Chain().Then(format, close, placement, onDisplayed).Run();
        }

        /// <summary>True when an ad displayed.</summary>
        public static UniTask<bool> ShowInterstitialAsync(string placement = null) => DisplayedAsync(AdFullScreenFormat.Interstitial, placement);

        /// <summary>As <see cref="ShowInterstitialAsync(string)"/>, after a notice that pauses the game. There is no notice when no ad is ready.</summary>
        public static UniTask<bool> ShowInterstitialAsync(AdBreakOptions notice, string placement = null) => NoticedAsync(AdFullScreenFormat.Interstitial, notice, placement);

        /// <summary>As <see cref="ShowInterstitialAsync(AdBreakOptions, string)"/>.</summary>
        public static UniTask<bool> ShowNativeInterstitialAsync(AdBreakOptions notice, string placement = null) => NoticedAsync(AdFullScreenFormat.NativeInterstitial, notice, placement);

        /// <summary>As <see cref="ShowRewardedInterstitialAsync(string)"/>, after a notice the player may skip the ad from, as Google requires for this format. There is no notice when no ad is ready.</summary>
        public static async UniTask<bool> ShowRewardedInterstitialAsync(AdBreakOptions notice, string placement = null) => (await Chain().Then(AdFullScreenFormat.RewardedInterstitial, placement).Run(notice)).Rewarded;

        private static async UniTask<bool> NoticedAsync(AdFullScreenFormat format, AdBreakOptions notice, string placement) => (await Chain().Then(format, placement).Run(notice)).AnyDisplayed;

        /// <summary>True when the player earned the reward; also while the format is suppressed, which rewards with no ad.</summary>
        public static UniTask<bool> ShowRewardedAsync(string placement = null) => RewardedAsync(AdFullScreenFormat.Rewarded, placement);

        /// <summary>As <see cref="ShowRewardedAsync"/>.</summary>
        public static UniTask<bool> ShowRewardedInterstitialAsync(string placement = null) => RewardedAsync(AdFullScreenFormat.RewardedInterstitial, placement);

        /// <summary>As <see cref="ShowInterstitialAsync(string)"/>.</summary>
        public static UniTask<bool> ShowAppOpenAsync(string placement = null) => DisplayedAsync(AdFullScreenFormat.AppOpen, placement);

        /// <summary>As <see cref="ShowInterstitialAsync(string)"/>; the ad closes as the page's Formats section says.</summary>
        public static UniTask<bool> ShowNativeInterstitialAsync(string placement = null) => DisplayedAsync(AdFullScreenFormat.NativeInterstitial, placement);

        /// <summary>As <see cref="ShowInterstitialAsync(string)"/>; the ad closes as <paramref name="close"/> says.</summary>
        public static UniTask<bool> ShowNativeInterstitialAsync(in AdCloseSettings close, string placement = null) => DisplayedAsync(AdFullScreenFormat.NativeInterstitial, close, placement);

        /// <summary>As <see cref="ShowInterstitialAsync(string)"/>; the ad closes as the page's Formats section says.</summary>
        public static UniTask<bool> ShowNativeAppOpenAsync(string placement = null) => DisplayedAsync(AdFullScreenFormat.NativeAppOpen, placement);

        /// <summary>As <see cref="ShowInterstitialAsync(string)"/>; the ad closes as <paramref name="close"/> says.</summary>
        public static UniTask<bool> ShowNativeAppOpenAsync(in AdCloseSettings close, string placement = null) => DisplayedAsync(AdFullScreenFormat.NativeAppOpen, close, placement);

        /// <summary>As <see cref="ShowInterstitialAsync(string)"/>; the ad closes as the page's Formats section says.</summary>
        public static UniTask<bool> ShowNativeEndCardAsync(string placement = null) => DisplayedAsync(AdFullScreenFormat.NativeEndCard, placement);

        /// <summary>As <see cref="ShowInterstitialAsync(string)"/>; the ad closes as <paramref name="close"/> says.</summary>
        public static UniTask<bool> ShowNativeEndCardAsync(in AdCloseSettings close, string placement = null) => DisplayedAsync(AdFullScreenFormat.NativeEndCard, close, placement);

        private static async UniTask<bool> DisplayedAsync(AdFullScreenFormat format, string placement) => (await ShowAsync(format, placement)).AnyDisplayed;
        private static async UniTask<bool> DisplayedAsync(AdFullScreenFormat format, AdCloseSettings close, string placement) => (await ShowAsync(format, close, placement)).AnyDisplayed;
        private static async UniTask<bool> RewardedAsync(AdFullScreenFormat format, string placement) => (await ShowAsync(format, placement)).Rewarded;

        /// <summary>Full-screen ads one after the other, such as an interstitial then the end card; a suppressed format's step is left out, and a suppressed rewarding one counts as rewarded.</summary>
        public static AdChain Chain() => new(IsReady ? host : null, format => IsSuppressed(format.ToFormat()) ? AdChainSkip.Suppressed : AdChainSkip.None);

        /// <summary>As <see cref="CanShow"/>, for the native collapsible.</summary>
        public static bool CanShowCollapsible => IsReady && !IsSuppressed(AdFormat.NativeCollapsible) && host.IsReady(AdFormat.NativeCollapsible);

        /// <summary>Collapsibles one after the other; one that shows nothing while the collapsible is suppressed.</summary>
        public static AdCollapsibleChain CollapsibleChain() => new(IsReady ? host : null, IsSuppressed(AdFormat.NativeCollapsible));

        /// <summary>
        /// One collapsible, closing as the page's Formats section says; <paramref name="onDisplayed"/> comes once it displays. Resolves to how many ads displayed.<br/>
        /// Before <see cref="IsReady"/>, as with no ad loaded, it resolves to 0 at once.
        /// </summary>
        public static UniTask<int> ShowCollapsibleAsync(Action onDisplayed = null) {
            return CollapsibleChain().Then(onDisplayed).Run();
        }

        /// <summary>One collapsible, closing as <paramref name="close"/> says; as <see cref="ShowCollapsibleAsync(Action)"/> otherwise.</summary>
        public static UniTask<int> ShowCollapsibleAsync(in AdCloseSettings close, Action onDisplayed = null) {
            return CollapsibleChain().Then(close, onDisplayed).Run();
        }

        /// <summary>
        /// The plan's steps one after the other, as <see cref="CollapsibleChain"/>; nothing for no plan, such as <see cref="AdCollapsiblePlan.Pick"/> found none.<br/>
        /// <paramref name="onDisplayed"/> comes once, when the first ad displays. Resolves to how many ads displayed.
        /// </summary>
        public static UniTask<int> ShowCollapsibleAsync(AdCollapsiblePlan plan, Action onDisplayed = null) {
            if (plan?.Steps is not { Length: > 0 } steps) return UniTask.FromResult(0);

            var chain = CollapsibleChain();
            for (var i = 0; i < steps.Length; i++) chain.Then(steps[i], i > 0 ? null : onDisplayed);
            return chain.Run();
        }

        /// <summary>Slides out whatever collapsible is up and ends its chain.</summary>
        public static void HideCollapsible() {
            if (IsReady) host.HideCollapsible();
        }

        #endregion

        #region On screen

        /// <summary>
        /// Shows the banner on the best initialized mediation; suppression retains this request until lifted.<br/>
        /// Before <see cref="IsReady"/> the request is kept and applied once ads start.
        /// </summary>
        public static void ShowBanner() {
            if (IsReady) host.ShowBanner();
            else bannerWanted = true;
        }

        public static void HideBanner() {
            if (IsReady) host.HideBanner();
            else bannerWanted = false;
        }

        /// <summary>As <see cref="ShowBanner"/>.</summary>
        public static void ShowMRec() {
            if (IsReady) host.ShowMRec();
            else mRecWanted = true;
        }

        public static void HideMRec() {
            if (IsReady) host.HideMRec();
            else mRecWanted = false;
        }

        /// <summary>
        /// A native MRec block on the best started mediation.<br/>
        /// Call after AdsSdk.Boot reports ready; the handle binds to the best initialized mediation.<br/>
        /// While the format is suppressed the block stays off, and comes back once that is lifted.
        /// </summary>
        public static NativeRectHandle CreateNativeMRec(Vector2Int sizePx) => Host.CreateNativeRect(AdFormat.NativeMRec, sizePx);

        /// <summary>As <see cref="CreateNativeMRec"/>, an in-feed cell.</summary>
        public static NativeRectHandle CreateNativeInFeed(Vector2Int sizePx) => Host.CreateNativeRect(AdFormat.NativeInFeed, sizePx);

        #endregion

        #region Suppression

        /// <summary>
        /// Holds a format back, such as every format a remove-ads purchase takes, or lets it through again.<br/>
        /// Suppressed, a full-screen format's step is left out of every chain, a rewarding one counting as rewarded; the banner, the MRec and the native blocks go off screen, and what the game wants of them comes back once lifted; a collapsible chain running is cut and does not come back.<br/>
        /// Not saved: the game sets it at every launch from its own source, such as the IAP ownership or its save, as early as it can; callable before the pack starts.
        /// </summary>
        public static void SetSuppressed(AdFormat format, bool on) {
            Defined(format);
            if (on ? suppressed.Add(format) : suppressed.Remove(format)) host?.ApplySuppressed(format);
        }

        public static bool IsSuppressed(AdFormat format) => suppressed.Contains(Defined(format));

        private static AdFormat Defined(AdFormat format) => Enum.IsDefined(typeof(AdFormat), format) ? format : throw new ArgumentException($"Undefined ad format {format}.", nameof(format));

        #endregion

        #region The manager

        /// <summary>The game's manager, created during AdsSdk.Boot.</summary>
        internal static IAdsManager Manager { get; private set; }

        /// <summary>The running manager as its own class, for the manager's <c>Ins</c>.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static T GetManager<T>() where T : class, IAdsManager {
            if (Manager is T manager) return manager;

            throw new InvalidOperationException(Manager != null
                ? $"{nameof(AdsSdk)}: the running manager is {Manager.GetType().Name}, not {typeof(T).Name}"
                : launched
                    ? $"{nameof(AdsSdk)}: no manager runs; the console says why"
                    : $"{nameof(AdsSdk)}: {typeof(T).Name}.Ins is read before the pack starts, through AdsSdk.Boot");
        }

        /// <summary>
        /// For the code the pack compiles into the game's manager class, which calls it before the first scene; the game never does.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Register(Type type, Func<IAdsManager> create) {
            if (managerType != null && managerType != type) {
                // Two assemblies that do not reference each other; the Editor reports it too.
                Debug.LogError($"{nameof(AdsSdk)}: both {managerType.FullName} and {type.FullName} implement {nameof(IAdsManager)}, so neither runs; keep one");
                managerConflict = true;
                return;
            }

            managerType   = type;
            createManager = create;
        }

        #endregion

        #region For the host

        private static AdsHost Host => IsReady ? host : throw new InvalidOperationException("Ads are not ready. Run AdsSdk.Boot and check its outcome before using ads.");

        internal static void RaisePaid(in AdImpression impression) {
            var copy = impression;
            Raise(Paid, handler => handler(copy));
        }

        // Only a full-screen step displays through a chain.
        internal static void RaiseDisplayed(AdFormat format, string placement) => Raise(Displayed, handler => handler((AdFullScreenFormat) format, placement));

        internal static void RaiseCollapsibleDisplayed() => Raise(CollapsibleDisplayed, handler => handler());

        internal static void RaiseLoaded(AdFormat format, string mediationId) => Raise(Loaded, handler => handler(format, mediationId));

        internal static void RaiseLoadFailed(AdFormat format, string mediationId, ResultError error) => Raise(LoadFailed, handler => handler(format, mediationId, error));

        internal static void RaiseUnityResumed(double seconds) => Raise(UnityResumed, handler => handler(seconds));

        internal static void RaisePlayerLeft() => Raise(PlayerLeft, handler => handler());

        internal static void RaisePlayerReturned(double awaySeconds) => Raise(PlayerReturned, handler => handler(awaySeconds));

        // Each handler alone, so that one failing in the game neither stops the others nor the pack's own bookkeeping.
        private static void Raise<T>(T handlers, Action<T> call) where T : Delegate {
            if (handlers == null) return;

            foreach (var handler in handlers.GetInvocationList()) {
                try {
                    call((T) handler);
                } catch (Exception exception) {
                    Debug.LogException(exception);
                }
            }
        }

        #endregion

        internal static async Task<BootResult> StartAsync(CancellationToken token) {
            launched = true;
            if (!Application.isEditor && Application.platform is not RuntimePlatform.Android and not RuntimePlatform.IPhonePlayer) {
                if (!unsupportedLogged) {
                    unsupportedLogged = true;
                    Debug.LogError($"AdsSdk: {Application.platform} is unsupported; ads require Android or iOS.");
                }
                return BootResult.NotApplicable($"Ads do not support {Application.platform}.", postcondition: true);
            }
            if (ConsentSdk.State is not { CanRequestAds: true } consent) return BootResult.Skipped("Consent does not allow ad requests.");
            StopStartup();
            // The Editor runs a copy, so that the manager's state neither dirties the asset nor outlives Play mode.
            var asset    = AdsSettings.Load();
            var settings = Application.isEditor ? UnityEngine.Object.Instantiate(asset) : asset;

            AdsEditorLayers.lowest = settings.EditorSortingOrder;
            host = new AdsHost(settings);
            Application.quitting += host.Dispose;

            lifecycle = new GameObject(nameof(AdsSdk)) { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(lifecycle);
            lifecycle.AddComponent<AdsLifecycle>().Host = host;

            if (Launches is 0) {
                Launches = PlayerPrefs.GetInt(LaunchesKey) + 1;
                PlayerPrefs.SetInt(LaunchesKey, Launches);
                PlayerPrefs.Save();
            }

            Manager = CreateManager(settings);
            var result = await host.InitializeAsync(consent, token);
            token.ThrowIfCancellationRequested();
            if (host.IsInitialized) {
                if (bannerWanted) host.ShowBanner();
                if (mRecWanted) host.ShowMRec();
                bannerWanted = mRecWanted = false;
                Manager?.Started();
            }
            return result;

            // The settings keep the fields the page edited; a class without them, never opened there, starts as written.
            // A project with no class of its own runs the pack's.
            static IAdsManager CreateManager(AdsSettings settings) {
                if (managerConflict) return null;

                if (managerType == null) {
                    managerType   = typeof(DefaultAdsManager);
                    createManager = () => new DefaultAdsManager();
                }

                var saved = settings.Manager;
                if (saved != null && saved.GetType() == managerType) return saved;

                if (saved != null) Debug.LogWarning($"{nameof(AdsSdk)}: the settings hold the fields of {saved.GetType().Name}, not {managerType.Name}, so {managerType.Name} runs with its own defaults; open Project Settings > RiseOn > Ads to take it in");
                return createManager();
            }
        }

        internal static void StopStartup() {
            if (host != null) {
                Application.quitting -= host.Dispose;
                host.Dispose(); host = null;
            }
            if (lifecycle != null) UnityEngine.Object.Destroy(lifecycle);
            lifecycle = null;
            Manager = null;
        }

        // Static state outlives a play session when the Editor skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics() {
            if (host != null) Application.quitting -= host.Dispose;

            host                 = null;
            lifecycle            = null;
            unsupportedLogged    = false;
            launched             = false;
            managerType          = null;
            createManager        = null;
            managerConflict      = false;
            Manager              = null;
            Launches             = 0;
            suppressed.Clear();
            bannerWanted         = false;
            mRecWanted           = false;
            bannerInset = new AdBannerInset(AdScreenPosition.Bottom, 0);
            mRecInset = new AdMRecInset(AdScreenPosition.Bottom, 0);
            bannerInsetChanged = null;
            mRecInsetChanged = null;
            Paid                 = null;
            Displayed            = null;
            CollapsibleDisplayed = null;
            Loaded               = null;
            LoadFailed           = null;
            PlayerLeft           = null;
            PlayerReturned       = null;
            UnityResumed         = null;
        }
    }

    // Mediations still need Unity pause callbacks even when the application stays visible.
    internal sealed class AdsLifecycle : MonoBehaviour {
        public AdsHost Host;

        private void Update() => Host?.UpdateBannerViewport();

        private void OnApplicationPause(bool paused) {
            Host?.OnApplicationPause(paused);
        }
    }
}