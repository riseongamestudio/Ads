using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>Reserves the MRec edge slot on stretched screen-space content. Does not control ads.</summary>
    [AddComponentMenu("RiseOn/Ads/MRec Inset")]
    public class MRecInset : AdSlotInset {
        internal override void Subscribe() => AdsSdk.MRecInsetChanged += Receive;
        internal override void Unsubscribe() => AdsSdk.MRecInsetChanged -= Receive;
        private void Receive(AdMRecInset value) => ApplySnapshot(value.Position, value.HeightPx);
    }
}