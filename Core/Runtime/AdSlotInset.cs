using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>Sets a stretched content container's edge inset from Ads, without safe margins.</summary>
    [ExecuteAlways, RequireComponent(typeof(RectTransform)), DisallowMultipleComponent]
    public abstract class AdSlotInset : MonoBehaviour {
        private RectTransform rect;
        private DrivenRectTransformTracker tracker;
        private AdScreenPosition position;
        private float heightPx;
        private bool applying;
        private readonly Vector3[] corners = new Vector3[4];

        protected virtual void OnEnable() {
            rect = (RectTransform) transform;
            tracker.Add(this, rect, DrivenTransformProperties.Anchors | DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.SizeDelta);
            Subscribe();
            Canvas.willRenderCanvases += Apply;
        }

        protected virtual void OnDisable() {
            Canvas.willRenderCanvases -= Apply;
            Unsubscribe();
            tracker.Clear();
            if (rect) {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
        }

        internal abstract void Subscribe();
        internal abstract void Unsubscribe();

        internal void ApplySnapshot(AdScreenPosition edge, float pixels) {
            position = edge;
            heightPx = pixels;
            if (position == AdScreenPosition.Center && pixels > 0)
                Debug.LogError(GetType().Name + ": Center does not define an edge inset", this);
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
            var fraction = height > 0 ? Mathf.Clamp01(heightPx / height) : 0;
            var min = Vector2.zero;
            var max = Vector2.one;
            switch (position) {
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