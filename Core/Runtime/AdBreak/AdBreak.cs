using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core.Pause;
using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>The notice, then the ad. The game stays paused from the notice until the last ad is gone.</summary>
    internal static class AdBreak {
        /// <param name="showAd">The chain the notice announces.</param>
        internal static async UniTask<AdChainResult> RunAsync(IAdChainHost host, AdBreakNotice notice, Func<UniTask<AdChainResult>> showAd) {
            using var stop = new CancellationTokenSource();
            // Nothing else may open over the notice, such as the ad on return.
            if (!host.TryBeginFullScreen(stop.Cancel)) return new AdChainResult(0, false, AdChainSkip.Busy);

            using var pause = IGameplayPauseHandler.Pause();
            // A banner under the popup's buttons invites clicks by mistake.
            host.HideRectAds();
            try {
                AdBreakView view = null;
                try {
                    view = UnityEngine.Object.Instantiate(host.BreakView);
                    UnityEngine.Object.DontDestroyOnLoad(view.gameObject);
                    if (!await view.RunAsync(notice, stop.Token)) return new AdChainResult(0, false, AdChainSkip.Declined);
                } catch (OperationCanceledException) when (stop.IsCancellationRequested) {
                    return new AdChainResult(0, false, AdChainSkip.NotReady);
                } catch (Exception exception) {
                    // A broken popup costs the notice, not the ad.
                    Debug.LogException(exception);
                } finally {
                    if (view != null) UnityEngine.Object.Destroy(view.gameObject);
                    host.EndFullScreen();
                }

                return await showAd();
            } finally {
                host.ShowRectAds();
            }
        }
    }
}