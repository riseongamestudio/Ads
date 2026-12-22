#if UNITY_EDITOR
using RiseOn.Core;
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Button = UnityEngine.UI.Button;
using ToolkitButton = UnityEngine.UIElements.Button;

namespace RiseOn.Ads.Tests.PlayMode {
    [UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
    public sealed class EditorPlaceholderInputTests {
        private AdsSettings settings;
        private int panelsBefore;
        private readonly System.Collections.Generic.List<GameObject> owned = new();

        [SetUp]
        public void SetUp() {
            Assert.That(GameSystems(), Is.Empty, "Use an empty scene.");
            settings = ScriptableObject.CreateInstance<AdsSettings>();
            panelsBefore = Resources.FindObjectsOfTypeAll<PanelSettings>().Length;
        }

        [UnityTearDown]
        public IEnumerator Cleanup() {
            EditorPlaceholders.Installed.HideBanner();
            EditorPlaceholders.Installed.HideMRec();
            foreach (var root in owned) if (root) Object.Destroy(root);
            owned.Clear();
            if (settings) Object.Destroy(settings);
            yield return null;
            yield return null;
            Assert.That(Resources.FindObjectsOfTypeAll<PanelSettings>().Length, Is.EqualTo(panelsBefore), "Release every owned panel.");
        }

        [UnityTest]
        public IEnumerator AllFormatsReceivePointerInputWithoutAnEventSystem() {
            foreach (var format in new[] { AdFormat.Banner, AdFormat.MRec, AdFormat.Interstitial }) {
                var listener = new Listener();
                var root = Show(format, listener);
                yield return Ready(root);
                Assert.That(root.GetComponentsInChildren<UnityEngine.UI.GraphicRaycaster>(true), Is.Empty, "Toolkit is the only pointer route.");
                Assert.That(root.GetComponents<UIDocument>(), Has.Length.EqualTo(1));
                var document = root.GetComponent<UIDocument>();
                Assert.That(document.panelSettings.themeStyleSheet, Is.Not.Null);
                Assert.That(document.panelSettings.sortingOrder, Is.EqualTo(root.GetComponent<Canvas>().sortingOrder + .5f));
                Assert.That(document.rootVisualElement.pickingMode, Is.EqualTo(PickingMode.Ignore));
                var cta = root.GetComponentsInChildren<Button>(true).Single(IsCta);
                // The test mediation has no URL. Count the existing uGUI event to catch duplicate delivery.
                var clicks = 0;
                cta.onClick.AddListener(() => ++clicks);
                Click(Target(root, cta));
                Assert.That(clicks, Is.EqualTo(1));
                Assert.That(GameSystems(), Is.Empty);
                Object.Destroy(root);
                yield return null;
                Assert.That(listener.closed, Is.EqualTo(format == AdFormat.Interstitial ? 1 : 0));
            }
        }

        [UnityTest]
        public IEnumerator ExistingGameModuleAndSelectionArePreserved() {
            var moduleType = GameModuleType;
            var game = new GameObject("Game EventSystem", typeof(EventSystem), moduleType);
            owned.Add(game);
            var system = game.GetComponent<EventSystem>();
            var module = game.GetComponent<BaseInputModule>();
            var selected = new GameObject("Game selection");
            owned.Add(selected);
            system.SetSelectedGameObject(selected);
            yield return null;
            var listener = new Listener();
            var root = Show(AdFormat.Interstitial, listener);
            yield return Ready(root);
            var close = root.GetComponentsInChildren<Button>(true).Single(b => b.name == "Control");
            Click(Target(root, close));
            yield return null;
            Assert.That(listener.closed, Is.EqualTo(1));
            Assert.That(EventSystem.current, Is.SameAs(system));
            Assert.That(system.GetComponents<BaseInputModule>(), Has.Length.EqualTo(1));
            Assert.That(system.GetComponent<BaseInputModule>(), Is.SameAs(module));
            Assert.That(module.enabled, Is.True);
            Assert.That(system.currentSelectedGameObject, Is.SameAs(selected));
            Assert.That(GameSystems(), Has.Length.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator AddingAGameEventSystemWhileOpenDoesNotDuplicateInput() {
            var root = Show(AdFormat.Banner, new Listener());
            yield return Ready(root);
            var game = new GameObject("Late Game EventSystem", typeof(EventSystem), GameModuleType);
            owned.Add(game);
            yield return Ready(root);
            var cta = root.GetComponentsInChildren<Button>(true).Single(IsCta);
            var clicks = 0;
            cta.onClick.AddListener(() => ++clicks);
            Click(Target(root, cta));
            Assert.That(clicks, Is.EqualTo(1));
            Assert.That(GameSystems(), Has.Length.EqualTo(1));
            Assert.That(game.GetComponents<BaseInputModule>(), Has.Length.EqualTo(1));
            Assert.That(root.GetComponentsInChildren<UnityEngine.UI.GraphicRaycaster>(true), Is.Empty);
        }

        [UnityTest]
        public IEnumerator RewardedFormatsRetainTheirGateAndRewardExactlyOnce() {
            foreach (var format in new[] { AdFormat.Rewarded, AdFormat.RewardedInterstitial }) {
                var listener = new Listener();
                var root = Show(format, listener);
                yield return Ready(root);
                var close = root.GetComponentsInChildren<Button>(true).Single(b => b.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.StartsWith("Reward in")));
                Assert.That(close.interactable, Is.False);
                Click(Target(root, close));
                Assert.That(listener.closed, Is.Zero);
                Assert.That(listener.rewarded, Is.Zero);
                yield return new WaitForSecondsRealtime(5.1f);
                yield return Ready(root);
                Assert.That(close.interactable, Is.True);
                Assert.That(listener.rewarded, Is.EqualTo(1), "Preserve the current renderer's reward-at-countdown-completion behavior.");
                Click(Target(root, close));
                yield return null;
                Assert.That(listener.closed, Is.EqualTo(1));
                Assert.That(listener.rewarded, Is.EqualTo(1));
            }
        }

        [UnityTest]
        public IEnumerator AppOpenCannotCloseEarlyAndNeverRewards() {
            var listener = new Listener();
            var root = Show(AdFormat.AppOpen, listener);
            yield return Ready(root);
            var close = root.GetComponentsInChildren<Button>(true).Single(b => b.name == "Return Pill");
            Assert.That(close.interactable, Is.False);
            Click(Target(root, close));
            Assert.That(listener.closed, Is.Zero);
            yield return new WaitForSecondsRealtime(2.1f);
            yield return Ready(root);
            Click(Target(root, close));
            yield return null;
            Assert.That(listener.closed, Is.EqualTo(1));
            Assert.That(listener.rewarded, Is.Zero);
        }

        [UnityTest]
        public IEnumerator HideReshowDocumentRebuildAndDestroyDoNotKeepCallbacksOrPanels() {
            var root = Show(AdFormat.Banner, new Listener());
            yield return Ready(root);
            var document = root.GetComponent<UIDocument>();
            var cta = root.GetComponentsInChildren<Button>(true).Single(IsCta);
            var clicks = 0;
            cta.onClick.AddListener(() => ++clicks);
            var retired = Target(root, cta);
            var panel = document.panelSettings;
            root.SetActive(false);
            Assert.That(document.panelSettings, Is.Null);
            Assert.That(retired.parent, Is.Null);
            using (var submit = NavigationSubmitEvent.GetPooled()) retired.SendEvent(submit);
            Assert.That(clicks, Is.Zero);
            yield return null;
            Assert.That(panel == null, Is.True);
            for (var i = 0; i < 3; ++i) {
                root.SetActive(true);
                yield return Ready(root);
                Assert.That(root.GetComponents<UIDocument>(), Has.Length.EqualTo(1));
                Assert.That(document.rootVisualElement.Query<ToolkitButton>().ToList(), Has.Count.EqualTo(1));
                Click(Target(root, cta));
                Assert.That(clicks, Is.EqualTo(i + 1));
                if (i < 2) { root.SetActive(false); yield return null; }
            }
            document.enabled = false;
            document.enabled = true;
            yield return Ready(root);
            Assert.That(document.rootVisualElement.Query<ToolkitButton>().ToList(), Has.Count.EqualTo(1));
            Click(Target(root, cta));
            Assert.That(clicks, Is.EqualTo(4));
            retired = Target(root, cta);
            Object.Destroy(root);
            yield return null;
            using (var submit = NavigationSubmitEvent.GetPooled()) retired.SendEvent(submit);
            Assert.That(clicks, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator TargetsFollowSlotGeometryAndLeaveGameOutsideTheSlot() {
            foreach (var format in new[] { AdFormat.Banner, AdFormat.MRec }) {
                var root = Show(format, new Listener());
                yield return Ready(root);
                var slot = (RectTransform)root.transform.GetChild(0).GetChild(0);
                var scale = root.GetComponent<Canvas>().scaleFactor;
                Assert.That(slot.rect.height * scale, Is.EqualTo(format == AdFormat.Banner ? EditorPlaceholders.Installed.BannerHeight(settings.Formats.Banner) : EditorPlaceholders.Installed.MRecHeight).Within(.02f));
                var cta = root.GetComponentsInChildren<Button>(true).Single(IsCta);
                var original = Target(root, cta).worldBound;
                AssertPixelEdges(original, (RectTransform)cta.transform);
                slot.anchoredPosition += new Vector2(3, 4);
                yield return Ready(root);
                var moved = Target(root, cta).worldBound;
                AssertPixelEdges(moved, (RectTransform)cta.transform);
                Assert.That(moved.x, Is.GreaterThan(original.x));
                Assert.That(moved.y, Is.LessThan(original.y));
                var tree = root.GetComponent<UIDocument>().rootVisualElement;
                Assert.That(tree.panel.Pick(new Vector2(0, 0)), Is.Null, "A slot must not consume the entire screen.");
                Object.Destroy(root);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator DisabledInactiveAndClippedControlsDoNotActivate() {
            var root = Show(AdFormat.Banner, new Listener());
            yield return Ready(root);
            var cta = root.GetComponentsInChildren<Button>(true).Single(IsCta);
            var clicks = 0;
            cta.onClick.AddListener(() => ++clicks);
            cta.interactable = false;
            yield return Ready(root);
            Click(Target(root, cta));
            Assert.That(clicks, Is.Zero);
            cta.interactable = true;
            cta.gameObject.SetActive(false);
            yield return Ready(root);
            Assert.That(Target(root, cta).resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            cta.gameObject.SetActive(true);
            var rect = (RectTransform)cta.transform;
            var clip = new GameObject("Input clip", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D)).GetComponent<RectTransform>();
            clip.SetParent(rect.parent, false);
            clip.sizeDelta = new Vector2(20, 20);
            rect.SetParent(clip, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(80, 40);
            yield return Ready(root);
            var bound = Target(root, cta).worldBound;
            AssertPixelEdges(bound, clip);
            var mapped = Target(root, cta);
            Assert.That(mapped.panel.Pick(new Vector2(bound.xMax + 1, bound.center.y)), Is.Not.SameAs(mapped));
            Assert.That(mapped.panel.Pick(new Vector2(bound.xMin - 1, bound.center.y)), Is.Not.SameAs(mapped));
            Click(Target(root, cta));
            Assert.That(clicks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator DestroyingAnUnfinishedRewardClosesOnceWithoutReward() {
            var listener = new Listener();
            var root = Show(AdFormat.RewardedInterstitial, listener);
            yield return Ready(root);
            Object.Destroy(root);
            yield return null;
            Assert.That(listener.displayed, Is.EqualTo(1));
            Assert.That(listener.closed, Is.EqualTo(1));
            Assert.That(listener.rewarded, Is.Zero);
        }

        private static void AssertPixelEdges(Rect actual, RectTransform source) {
            // UI Toolkit snaps each edge independently to whole pixels. Width and
            // displacement are differences of two snapped edges, not rounded lengths.
            var corners = new Vector3[4];
            source.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            Assert.That(actual.xMin, Is.EqualTo(Mathf.Round(min.x)), "left");
            Assert.That(actual.xMax, Is.EqualTo(Mathf.Round(max.x)), "right");
            Assert.That(actual.yMin, Is.EqualTo(Mathf.Round(Screen.height - max.y)), "top");
            Assert.That(actual.yMax, Is.EqualTo(Mathf.Round(Screen.height - min.y)), "bottom");
        }

        private GameObject Show(AdFormat format, Listener listener) {
            var previews = EditorPlaceholders.Installed;
            if (format == AdFormat.Banner) previews.ShowBanner(typeof(EditorPlaceholderInputTests), settings.Formats.Banner);
            else if (format == AdFormat.MRec) previews.ShowMRec(typeof(EditorPlaceholderInputTests), settings.Formats.MRec);
            else previews.ShowFullScreen(typeof(EditorPlaceholderInputTests), format, listener);
            var root = GameObject.Find(format == AdFormat.Banner ? "Banner Placeholder" : format == AdFormat.MRec ? "MRec Placeholder" : "Ad Placeholder");
            Assert.That(root, Is.Not.Null);
            owned.Add(root);
            return root;
        }

        private static IEnumerator Ready(GameObject root) {
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            Assert.That(root.GetComponent<UIDocument>()?.rootVisualElement.panel, Is.Not.Null);
        }

        private static EventSystem[] GameSystems() {
            return Object.FindObjectsByType<EventSystem>();
        }

        private static Type GameModuleType => Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem") ?? typeof(StandaloneInputModule);

        private static bool IsCta(Button b) => b.name == "Action Background" || b.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text == "Install");

        private static ToolkitButton Target(GameObject root, Button source) => root.GetComponent<UIDocument>().rootVisualElement.Query<ToolkitButton>().ToList().Single(b => ReferenceEquals(b.userData, source));

        // Dispatch both halves through the panel's picked target, not directly to the desired button.
        private static void Click(ToolkitButton button) {
            var position = button.worldBound.center;
            var picked = button.panel.Pick(position);
            if (button.enabledInHierarchy) Assert.That(picked == button || (picked != null && button.Contains(picked)), Is.True, button.name + " must be the visible pointer target.");
            if (picked == null) return;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 0, mousePosition = position })) picked.SendEvent(down);
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, button = 0, mousePosition = position })) picked.SendEvent(up);
        }

        private sealed class Listener : IAdShowListener {
            internal int displayed, closed, rewarded;
            public void OnDisplayed() => ++displayed;
            public void OnClosed() => ++closed;
            public void OnRewarded() => ++rewarded;
            public void OnFailed(ResultError error) => Assert.Fail(error.ToString());
        }
    }
}
#endif