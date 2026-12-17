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

    /// <summary>Optional size source for a mediation that serves MRec. Heights exclude safe margins.</summary>
    public interface IMRecSlot {
        /// <summary>Reserved slot height in Unity screen pixels, or zero when the slot is unavailable.</summary>
        float MRecHeightPx { get; }
    }
}