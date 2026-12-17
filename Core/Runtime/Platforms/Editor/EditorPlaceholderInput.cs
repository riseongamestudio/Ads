using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Button = UnityEngine.UI.Button;
using ToolkitButton = UnityEngine.UIElements.Button;

namespace RiseOn.Ads.Platforms.Editor {
    // The native preview's input pattern: uGUI keeps the drawing and gates; one owned Toolkit panel receives input.
    [DisallowMultipleComponent]
    internal sealed class EditorPlaceholderInput : MonoBehaviour {
        internal RectTransform BlockingRect;
        private readonly List<Binding> bindings = new();
        private readonly Vector3[] corners = new Vector3[4];
        private Canvas canvas;
        private UIDocument document;
        private PanelSettings settings;
        private VisualElement tree, blocker;
        private bool started;

        private sealed class Binding {
            internal Button source;
            internal ToolkitButton target;
            internal Action click;
        }

        // Show finishes constructing the tree before Start discovers its controls, including the hidden end card.
        private void Start() { started = true; Open(); }
        private void OnEnable() { if (started) Open(); }

        private void Open() {
            if (settings != null) return;
            try {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(EditorPlaceholderInput).Assembly);
                var theme = package == null ? null : UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(package.assetPath + "/Editor/AdsPlaceholderInput.tss");
                if (theme == null) throw new InvalidOperationException("Ads: missing placeholder input theme.");
                canvas = GetComponent<Canvas>();
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                settings.hideFlags = HideFlags.HideAndDontSave;
                settings.themeStyleSheet = theme;
                settings.scaleMode = PanelScaleMode.ConstantPixelSize;
                settings.sortingOrder = canvas.sortingOrder + .5f;
                if (document == null) document = gameObject.AddComponent<UIDocument>();
                document.panelSettings = settings;
                document.enabled = true;
                foreach (var source in GetComponentsInChildren<Button>(true)) bindings.Add(new Binding { source = source });
                Rebuild();
                // After uGUI layout: follow resizing, safe areas and the reward/end-card transition.
                Canvas.willRenderCanvases += Sync;
            } catch {
                Release();
                throw;
            }
        }

        private void Rebuild() {
            ClearTargets();
            tree = document.rootVisualElement;
            tree.Clear();
            tree.pickingMode = PickingMode.Ignore;
            tree.StretchToParentSize();
            blocker = new VisualElement { name = "placeholder-blocker" };
            blocker.style.position = Position.Absolute;
            tree.Add(blocker);
            foreach (var binding in bindings) {
                var source = binding.source;
                if (source == null) continue;
                var target = new ToolkitButton { name = source.name, userData = source, focusable = false };
                target.style.position = Position.Absolute;
                // Opacity leaves picking intact; Toolkit hover/disabled/focus pixels never cover the renderer.
                target.style.opacity = 0;
                target.style.marginLeft = target.style.marginRight = target.style.marginTop = target.style.marginBottom = 0;
                target.style.minWidth = target.style.minHeight = 0;
                target.style.paddingLeft = target.style.paddingRight = target.style.paddingTop = target.style.paddingBottom = 0;
                target.style.borderLeftWidth = target.style.borderRightWidth = target.style.borderTopWidth = target.style.borderBottomWidth = 0;
                binding.target = target;
                binding.click = () => {
                    if (isActiveAndEnabled && canvas.isActiveAndEnabled && document.enabled && source != null && source.IsActive() && source.IsInteractable()) source.onClick.Invoke();
                };
                target.clicked += binding.click;
                tree.Add(target);
            }
        }

        internal void Sync() {
            if (document == null || !document.enabled || settings == null) return;
            if (tree != document.rootVisualElement) Rebuild();
            if (tree.panel == null) return;
            settings.sortingOrder = canvas.sortingOrder + .5f;
            var showing = canvas.isActiveAndEnabled;
            blocker.style.display = showing && BlockingRect != null && BlockingRect.gameObject.activeInHierarchy ? DisplayStyle.Flex : DisplayStyle.None;
            if (BlockingRect != null) Place(blocker, Bounds(BlockingRect));
            foreach (var binding in bindings) {
                var source = binding.source;
                var target = binding.target;
                if (target == null) continue;
                var visible = showing && source != null && source.IsActive();
                target.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                target.SetEnabled(visible && source.IsInteractable());
                if (visible) Place(target, Bounds((RectTransform)source.transform));
            }
        }

        private Rect Bounds(RectTransform rect) {
            var bounds = Intersect(ScreenRect(rect), new Rect(0, 0, Screen.width, Screen.height));
            for (var parent = rect.parent; parent != null; parent = parent.parent) {
                var mask = parent.GetComponent<Mask>();
                var rectMask = parent.GetComponent<RectMask2D>();
                if ((mask != null && mask.isActiveAndEnabled) || (rectMask != null && rectMask.isActiveAndEnabled)) bounds = Intersect(bounds, ScreenRect((RectTransform)parent));
            }
            return bounds;
        }

        private Rect ScreenRect(RectTransform rect) {
            rect.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Rect Intersect(Rect a, Rect b) {
            var min = Vector2.Max(a.min, b.min);
            return Rect.MinMaxRect(min.x, min.y, Mathf.Max(min.x, Mathf.Min(a.xMax, b.xMax)), Mathf.Max(min.y, Mathf.Min(a.yMax, b.yMax)));
        }

        private void Place(VisualElement element, Rect bounds) {
            var min = RuntimePanelUtils.ScreenToPanel(tree.panel, new Vector2(bounds.xMin, Screen.height - bounds.yMax));
            var max = RuntimePanelUtils.ScreenToPanel(tree.panel, new Vector2(bounds.xMax, Screen.height - bounds.yMin));
            element.style.left = min.x;
            element.style.top = min.y;
            element.style.width = Mathf.Max(0, max.x - min.x);
            element.style.height = Mathf.Max(0, max.y - min.y);
        }

        private void ClearTargets() {
            foreach (var binding in bindings) {
                if (binding.target != null) {
                    binding.target.clicked -= binding.click;
                    binding.target.RemoveFromHierarchy();
                }
                binding.target = null;
                binding.click = null;
            }
        }

        private void Release() {
            Canvas.willRenderCanvases -= Sync;
            ClearTargets();
            bindings.Clear();
            tree?.Clear();
            tree = blocker = null;
            if (document != null) {
                document.enabled = false;
                document.panelSettings = null;
            }
            if (settings != null) Destroy(settings);
            settings = null;
        }

        // Also retire picking when only the drawing Canvas is disabled (the bridge stays enabled).
        private void LateUpdate() { if (canvas != null && !canvas.isActiveAndEnabled) Sync(); }
        private void OnDisable() => Release();
        private void OnDestroy() => Release();
    }
}