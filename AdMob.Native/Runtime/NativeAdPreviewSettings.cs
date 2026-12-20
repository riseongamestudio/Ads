using UnityEngine;

namespace RiseOn.Ads.AdMob.Native {
    /// <summary>Project-owned defaults for standalone Editor native-ad previews.</summary>
    public sealed class NativeAdPreviewSettings : ScriptableObject {
        public const string ResourceName = "NativeAdMobPreviewSettings";
        public const int MinimumOrder = 30000;
        public const int MaximumOrder = 32762;

        [SerializeField] int sortingOrder = MinimumOrder;

        public int SortingOrder {
            get => Mathf.Clamp(sortingOrder, MinimumOrder, MaximumOrder);
            set => sortingOrder = Mathf.Clamp(value, MinimumOrder, MaximumOrder);
        }

        public static int Resolve(int configured) {
            if (configured != MinimumOrder) return Mathf.Clamp(configured, MinimumOrder, MaximumOrder);
            var settings = Resources.Load<NativeAdPreviewSettings>(ResourceName);
            return settings == null ? MinimumOrder : settings.SortingOrder;
        }
    }
}