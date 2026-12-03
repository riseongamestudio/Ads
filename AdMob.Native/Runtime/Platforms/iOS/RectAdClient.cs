using System;
using UnityEngine;

namespace RiseOn.Ads.AdMob.Native.Platforms.IOS {
    internal sealed class RectAdClient : IRectAdClient, INativeAdSharedHandlers {
        private readonly IRectAdCallbacks callbacks;
        private IntPtr handle;
        private int instanceId;
        private Vector2Int positionPx;

        internal RectAdClient(
            RectAd.Settings settings
          , IRectAdCallbacks callbacks) {
            this.callbacks = callbacks;
            instanceId = NativeAdBridge.Register(this);
            handle = NativeAdBridge.RANRectAdCreate(
                settings.AdUnitId
              , settings.CacheSize
              , instanceId);
            if (handle == IntPtr.Zero) return;

            NativeAdBridge.RANRectAdSetListener(
                handle
              , NativeAdBridge.onLoadingStartedCallback
              , NativeAdBridge.onLoadingCompletedCallback
              , NativeAdBridge.onAdPaidCallback
              , NativeAdBridge.onRectAdDisplayedCallback
              , NativeAdBridge.onRectAdShowNotReadyCallback
              , NativeAdBridge.onRectAdPresentationFailedCallback);
        }

        public void SetSize(Vector2Int sizePx, int roundCornerPx, int generation) {
            if (handle == IntPtr.Zero) return;

            NativeAdBridge.RANRectAdConfigure(
                handle
              , positionPx.x
              , positionPx.y
              , sizePx.x
              , sizePx.y
              , roundCornerPx
              , generation);
        }

        public void SetPosition(Vector2Int newPositionPx) {
            positionPx = newPositionPx;
            if (handle == IntPtr.Zero) return;

            NativeAdBridge.RANRectAdSetPosition(
                handle
              , newPositionPx.x
              , newPositionPx.y);
        }

        public void Show(int generation) {
            if (handle == IntPtr.Zero) return;

            NativeAdBridge.RANRectAdShow(handle, generation);
        }

        public void Hide(int generation) {
            if (handle == IntPtr.Zero) return;

            NativeAdBridge.RANRectAdHide(handle, generation);
        }

        public void Release() {
            var releasedHandle = handle;
            handle = IntPtr.Zero;
            if (releasedHandle != IntPtr.Zero) {
                NativeAdBridge.RANRectAdRelease(releasedHandle);
            }
            NativeAdBridge.Unregister(instanceId);
        }

        // Nothing downstream listens for a load beginning, and neither
        // AdMob nor MAX reports one. The trampoline still arrives.
        void INativeAdSharedHandlers.HandleLoadingStarted() {}

        void INativeAdSharedHandlers.HandleLoadingCompleted(
            int errorCode
          , string errorMessage
          , int cachedCount
          , int cacheSize)
            => callbacks.OnLoadingCompleted(
                errorCode
              , errorMessage
              , cachedCount
              , cacheSize);

        void INativeAdSharedHandlers.HandleAdPaid(
            string source
          , string adUnitId
          , double value
          , string currencyCode
          , int precision)
            // Precision is reported by the SDK but nothing downstream asks
            // for it, so it stops here rather than riding along unused.
            => callbacks.OnAdPaid(source, adUnitId, value, currencyCode);

        internal void HandleDisplayed(int generation) => callbacks.OnDisplayed(generation);

        internal void HandleShowNotReady(int generation) => callbacks.OnShowNotReady(generation);

        internal void HandlePresentationFailed(int generation, int errorCode, string errorMessage)
            => callbacks.OnDisplayFailed(generation, errorCode, errorMessage);
    }
}