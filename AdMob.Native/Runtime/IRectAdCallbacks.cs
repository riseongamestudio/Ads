namespace RiseOn.Ads.AdMob.Native {
    // Callbacks may arrive on any thread; the wrapper gates them without changing threads.
    internal interface IRectAdCallbacks {
        void OnLoadingCompleted(
            int errorCode
          , string errorMessage
          , int cachedCount
          , int cacheSize, string network, string adId);
        void OnAdPaid(
            string source
          , string adUnitId
          , double value
          , string currencyCode);
        void OnDisplayed(int generation);
        void OnShowNotReady(int generation);
        void OnDisplayFailed(int generation, int errorCode, string errorMessage);
    }
}