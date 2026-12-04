using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>Sets a stretched content container's edge inset from Ads, without safe margins.</summary>
    [ExecuteAlways, AddComponentMenu("RiseOn/Ads/Banner Inset"), RequireComponent(typeof(RectTransform)), DisallowMultipleComponent]
    public class BannerInset : MonoBehaviour {
        private RectTransform rect;
        private DrivenRectTransformTracker tracker;
        private AdBannerInset inset;
        private bool applying;
        private readonly Vector3[] corners = new Vector3[4];

        protected virtual void OnEnable() {
            rect = (RectTransform) transform;
            tracker.Add(this, rect, DrivenTransformProperties.Anchors | DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.SizeDelta);
            AdsSdk.BannerInsetChanged += ApplySnapshot;
            Canvas.willRenderCanvases += Apply;
        }

        protected virtual void OnDisable() {
            Canvas.willRenderCanvases -= Apply;
            AdsSdk.BannerInsetChanged -= ApplySnapshot;
            tracker.Clear();
            if (rect) {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
        }

        private void ApplySnapshot(AdBannerInset value) {
            inset = value;
            if (value.Position is AdScreenPosition.Center) Debug.LogError("BannerInset: Center does not define an edge inset", this);
            Apply();
        }

        protected virtual void OnRectTransformDimensionsChange() {
            if (isActiveAndEnabled) Apply();
        }

        protected virtual void OnTransformParentChanged() {
            if (isActiveAndEnabled) Apply();
        }

        private void Apply() {
            if (applying || !rect || rect.parent is not RectTransform parent) return;
            var canvas = GetComponentInParent<Canvas>();
            if (!canvas || canvas.rootCanvas.renderMode is RenderMode.WorldSpace) return;
            var camera = canvas.rootCanvas.renderMode is RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            parent.GetWorldCorners(corners);
            var bottom = RectTransformUtility.WorldToScreenPoint(camera, corners[0]).y;
            var top = RectTransformUtility.WorldToScreenPoint(camera, corners[1]).y;
            var height = Mathf.Abs(top - bottom);
            var fraction = height > 0 ? Mathf.Clamp01(inset.HeightPx / height) : 0;
            var min = Vector2.zero;
            var max = Vector2.one;
            switch (inset.Position) {
                case AdScreenPosition.TopLeft:
                case AdScreenPosition.Top:
                case AdScreenPosition.TopRight:
                    max.y -= fraction;
                    break;
                case AdScreenPosition.BottomLeft:
                case AdScreenPosition.Bottom:
                case AdScreenPosition.BottomRight:
                    min.y += fraction;
                    break;
                case AdScreenPosition.Center:
                    break;
            }

            applying = true;
            try {
                if (rect.anchorMin != min) rect.anchorMin = min;
                if (rect.anchorMax != max) rect.anchorMax = max;
                if (rect.offsetMin != Vector2.zero) rect.offsetMin = Vector2.zero;
                if (rect.offsetMax != Vector2.zero) rect.offsetMax = Vector2.zero;
            } finally {
                applying = false;
            }
        }
    }
}