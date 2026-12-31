using UnityEngine;

namespace RiseOn.Ads.AdMob.Native.Platforms.Android {
    // The interface and method names must match the Java side exactly:
    // AndroidJavaProxy dispatches by name. Callbacks arrive on JNI threads;
    // the core wrapper gates them without changing threads.
    internal sealed class RectAdListenerProxy : AndroidJavaProxy {
        private const string JavaListenerClassName = "com.riseon.ads.admobnative.RectAdListener";

        private readonly IRectAdCallbacks callbacks;

        internal RectAdListenerProxy(IRectAdCallbacks callbacks)
            : base(JavaListenerClassName) {
            this.callbacks = callbacks;
        }

        // Nothing downstream listens for a load beginning, and neither
        // AdMob nor MAX reports one. The native contract still calls it.
        public void OnLoadingStarted() {}

        public void OnLoadingCompleted(
            int errorCode
          , string errorMessage
          , int cachedCount
          , int cacheSize, string network, string adId)
            => callbacks.OnLoadingCompleted(
                errorCode
              , errorMessage
              , cachedCount
              , cacheSize, network, adId);

        public void OnAdPaid(
            string adSource
          , string adUnitId
          , double value
          , string currencyCode
          , int precision)
            // Precision is reported by the SDK but nothing downstream asks
            // for it, so it stops here rather than riding along unused.
            => callbacks.OnAdPaid(adSource, adUnitId, value, currencyCode);

        public void OnDisplayed(int generation) => callbacks.OnDisplayed(generation);

        public void OnShowNotReady(int generation) => callbacks.OnShowNotReady(generation);

        // Named for the Java interface method, not the C# callback it
        // forwards to: AndroidJavaProxy dispatches by name, so a name that
        // differs from the Java one silently swallows every failure it reports.
        public void OnPresentationFailed(int generation, int errorCode, string errorMessage)
            => callbacks.OnDisplayFailed(generation, errorCode, errorMessage);
    }
}