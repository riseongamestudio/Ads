using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>Reserves the Banner edge slot on stretched screen-space content. Does not control ads.</summary>
    [AddComponentMenu("RiseOn/Ads/Banner Inset")]
    public class BannerInset : AdSlotInset {
        internal override void Subscribe() => AdsSdk.BannerInsetChanged += Receive;
        internal override void Unsubscribe() => AdsSdk.BannerInsetChanged -= Receive;
        private void Receive(AdBannerInset value) => ApplySnapshot(value.Position, value.HeightPx);
    }
}