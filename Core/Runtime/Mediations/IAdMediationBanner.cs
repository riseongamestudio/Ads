namespace RiseOn.Ads {
    public interface IAdMediationBanner : IAdMediation {
        /// <summary>Rebuilds the slot for the current viewport and reports its height before loading, on Unity's thread.</summary>
        void RefreshBanner();
        void ShowBanner();
        void HideBanner();
    }

    public interface IAdMediationMRec : IAdMediation {
        void ShowMRec();
        void HideMRec();
    }
}