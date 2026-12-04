using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Screen = UnityEngine.Device.Screen;
using ToolkitButton = UnityEngine.UIElements.Button;

namespace RiseOn.Ads.AdMob.Native.Platforms.Editor {
    internal sealed partial class EditorAd {
        private sealed class PreviewAction {
            internal RectTransform rect;
            internal Action invoke;
            internal ToolkitButton button;
        }

        private readonly List<PreviewAction> actions = new();
        private UIDocument inputDocument;
        private PanelSettings inputSettings;
        private VisualElement slideBlocker;

        private void AddAction(RectTransform rect, Action invoke) {
            var action = new PreviewAction { rect = rect, invoke = invoke };
            actions.Add(action);
            if (inputDocument != null) CreateAction(action);
        }

        private void RemoveAction(RectTransform rect) {
            var index = actions.FindIndex(action => action.rect == rect);
            if (index < 0) return;
            actions[index].button?.RemoveFromHierarchy();
            actions.RemoveAt(index);
        }

        // Retire a replaced subtree before Unity destroys its transforms.
        private void RemoveActions(Transform parent) {
            for (var i = actions.Count - 1; i >= 0; --i) {
                var action = actions[i];
                if (action.rect != null && (parent == null || !action.rect.IsChildOf(parent))) continue;
                action.button?.RemoveFromHierarchy();
                action.rect = null;
                actions.RemoveAt(i);
            }
        }

        private void CreateInput() {
            inputSettings = ScriptableObject.CreateInstance<PanelSettings>();
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(EditorAd).Assembly);
            inputSettings.themeStyleSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(package.assetPath + "/Editor/NativeAdPreview.tss");
            if (inputSettings.themeStyleSheet == null) throw new InvalidOperationException("Native ad preview theme is missing.");
            inputSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            inputSettings.sortingOrder = GetComponent<Canvas>().sortingOrder + .5f;
            inputDocument = gameObject.AddComponent<UIDocument>();
            inputDocument.panelSettings = inputSettings;
            RebuildInput();
        }

        private void RebuildInput() {
            var root = inputDocument.rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.StretchToParentSize();
            slideBlocker = new VisualElement { name = "Sliding Panel", pickingMode = PickingMode.Position };
            slideBlocker.style.position = Position.Absolute;
            slideBlocker.style.display = DisplayStyle.None;
            root.Add(slideBlocker);
            RemoveActions(null);
            foreach (var action in actions) CreateAction(action);
            SyncInput();
        }

        private void CreateAction(PreviewAction action) {
            var button = new ToolkitButton(() => {
                if (!dismissed && canvasGroup.interactable && action.rect != null && action.rect.gameObject.activeInHierarchy) action.invoke();
            }) { name = action.rect.name, tooltip = action.rect.name };
            button.style.position = Position.Absolute;
            button.style.backgroundColor = Color.clear;
            button.style.borderLeftWidth = button.style.borderRightWidth = 0;
            button.style.borderTopWidth = button.style.borderBottomWidth = 0;
            button.style.marginLeft = button.style.marginRight = 0;
            button.style.marginTop = button.style.marginBottom = 0;
            button.style.paddingLeft = button.style.paddingRight = 0;
            button.style.paddingTop = button.style.paddingBottom = 0;
            button.style.minWidth = button.style.minHeight = 0;
            action.button = button;
            inputDocument.rootVisualElement.Add(button);
        }

        // Keep input on the painted assets through slides, resizing, and safe-area changes.
        private void SyncInput() {
            if (inputDocument == null) return;
            RemoveActions(null);
            var root = inputDocument.rootVisualElement;
            if (root.childCount != actions.Count + 1) {
                RebuildInput();
                return;
            }
            if (root.panel == null) return;
            // Moving panels retain touches over their visible area without activating assets.
            var blocking = !dismissed && slide is not Slide.None && panel != null && panel.gameObject.activeInHierarchy;
            slideBlocker.style.display = blocking ? DisplayStyle.Flex : DisplayStyle.None;
            if (blocking) PlaceInput(slideBlocker, Intersection(ScreenRect(panel), new(0f, 0f, Screen.width, Screen.height)), root.panel);
            foreach (var action in actions) {
                var rect = action.rect;
                var visible = !dismissed && canvasGroup.interactable && rect != null && rect.gameObject.activeInHierarchy && rect.lossyScale.sqrMagnitude > .001f;
                action.button.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visible) continue;
                var bounds = ScreenRect(rect);
                for (var parent = rect.parent; parent != null; parent = parent.parent) {
                    if (parent.GetComponent<Mask>() == null && parent.GetComponent<RectMask2D>() == null) continue;
                    bounds = Intersection(bounds, ScreenRect((RectTransform)parent));
                }
                bounds = Intersection(bounds, ScreenRect(panel));
                PlaceInput(action.button, bounds, root.panel);
                if (rect == closeButton || rect == appBar) action.button.BringToFront();
            }

            static void PlaceInput(VisualElement element, Rect bounds, IPanel panel) {
                var min = RuntimePanelUtils.ScreenToPanel(panel, new(bounds.xMin, Screen.height - bounds.yMax));
                var max = RuntimePanelUtils.ScreenToPanel(panel, new(bounds.xMax, Screen.height - bounds.yMin));
                element.style.left = min.x;
                element.style.top = min.y;
                element.style.width = Mathf.Max(0f, max.x - min.x);
                element.style.height = Mathf.Max(0f, max.y - min.y);
            }

            static Rect Intersection(Rect a, Rect b) {
                return Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
                        Mathf.Max(Mathf.Max(a.xMin, b.xMin), Mathf.Min(a.xMax, b.xMax)),
                        Mathf.Max(Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.yMax, b.yMax)));
            }
        }

        private static Rect ScreenRect(RectTransform rect) {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void OnEnable() {
            if (inputDocument != null) RebuildInput();
        }

        private void OnDestroy() {
            if (inputSettings != null) Destroy(inputSettings);
        }
    }
}