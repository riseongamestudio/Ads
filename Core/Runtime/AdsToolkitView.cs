using System;
using UnityEngine;
using UnityEngine.UIElements;
using Screen = UnityEngine.Device.Screen;

namespace RiseOn.Ads {
    // Owns one runtime panel; decorative containers never intercept the game outside the view.
    internal sealed class AdsToolkitView : MonoBehaviour {
        internal static Func<bool> isDark;
        private PanelSettings panelSettings;
        private float openedAt;
        internal UIDocument Document { get; private set; }
        internal VisualElement Area { get; private set; }
        internal float Scale => Mathf.Min(Screen.width, Screen.height) / 360f;

        internal static AdsToolkitView Create(string name, int sortingOrder) {
            var theme = Resources.Load<ThemeStyleSheet>("RiseOnAdsTheme");
            if (!theme) throw new InvalidOperationException("Ads: missing RiseOnAdsTheme");
            var root = new GameObject(name);
            DontDestroyOnLoad(root);
            var view = root.AddComponent<AdsToolkitView>();
            view.panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            view.panelSettings.hideFlags = HideFlags.HideAndDontSave;
            view.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            view.panelSettings.sortingOrder = sortingOrder;
            view.panelSettings.themeStyleSheet = theme;
            view.Document = root.AddComponent<UIDocument>();
            view.Document.panelSettings = view.panelSettings;
            var tree = view.Document.rootVisualElement;
            tree.pickingMode = PickingMode.Ignore;
            AdsToolkit.Fill(tree);
            view.Area = new VisualElement { name = "safe-area", pickingMode = PickingMode.Ignore };
            tree.Add(view.Area);
            view.openedAt = Time.unscaledTime;
            view.Update();
            return view;
        }

        internal static bool IsDark {
            get {
#if UNITY_EDITOR
                return UnityEditor.EditorGUIUtility.isProSkin;
#else
                return isDark?.Invoke() ?? throw new InvalidOperationException("Ads: no platform appearance installed");
#endif
            }
        }

        internal static Color Surface => IsDark ? new Color(.16f, .16f, .17f) : Color.white;
        internal static Color Ink => IsDark ? new Color(.89f, .89f, .89f) : new Color(.12f, .12f, .12f);

        private void Update() {
            if (!Document) return;
            panelSettings.scale = Scale;
            var safe = Screen.safeArea;
            Area.style.position = Position.Absolute;
            Area.style.left = safe.xMin / Scale;
            Area.style.right = (Screen.width - safe.xMax) / Scale;
            Area.style.top = (Screen.height - safe.yMax) / Scale;
            Area.style.bottom = safe.yMin / Scale;
            Document.rootVisualElement.style.opacity = Mathf.Clamp01((Time.unscaledTime - openedAt) / .12f);
        }

        private void OnDestroy() {
            if (Document) Document.panelSettings = null;
            if (panelSettings) Destroy(panelSettings);
        }
    }

    internal static class AdsToolkit {
        internal static VisualElement Box(VisualElement parent, string name, Color color, float radius = 0) {
            var box = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            box.style.backgroundColor = color;
            Round(box, radius);
            parent.Add(box);
            return box;
        }

        internal static Label Text(VisualElement parent, string text, float size = 14) {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = AdsToolkitView.Ink;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.maxWidth = Length.Percent(100);
            label.style.flexShrink = 0;
            parent.Add(label);
            return label;
        }

        internal static Button Button(VisualElement parent, string name, string text, Action action) {
            var button = new Button(action) { name = name, text = text };
            button.style.minHeight = 40;
            button.style.flexShrink = 0;
            button.style.fontSize = 14;
            button.style.backgroundColor = new Color(.1f, .45f, .91f);
            button.style.color = Color.white;
            button.style.borderLeftWidth = button.style.borderRightWidth = button.style.borderTopWidth = button.style.borderBottomWidth = 0;
            Round(button, 20);
            parent.Add(button);
            return button;
        }

        internal static void Round(VisualElement element, float radius) {
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;
        }

        internal static void Fill(VisualElement element, float inset = 0) {
            element.style.position = Position.Absolute;
            element.style.left = element.style.right = element.style.top = element.style.bottom = inset;
        }
    }
}