using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RiseOn.Ads.Tests.PlayMode {
    [UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
    public class ToolkitViewTests {
        [UnityTearDown]
        public IEnumerator Cleanup() {
            AdsDebugger.Hide();
            EditorPlaceholders.Installed.HideBanner();
            EditorPlaceholders.Installed.HideMRec();
            foreach (var name in new[] { "Ad Placeholder", "Game EventSystem" }) {
                var owned = GameObject.Find(name);
                if (owned) Object.Destroy(owned);
            }
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ViewsWorkWithoutAnEventSystem() {
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None), Is.Empty);
            yield return ExerciseViews();
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ViewsPreserveTheGamesEventSystem() {
            var moduleType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem") ?? typeof(StandaloneInputModule);
            var owner = new GameObject("Game EventSystem", typeof(EventSystem), moduleType);
            try {
                var system = owner.GetComponent<EventSystem>();
                var module = owner.GetComponent<BaseInputModule>();
                yield return ExerciseViews();
                Assert.That(EventSystem.current, Is.SameAs(system));
                Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
                Assert.That(system.GetComponents<BaseInputModule>(), Has.Length.EqualTo(1));
                Assert.That(system.GetComponent<BaseInputModule>(), Is.SameAs(module));
                Assert.That(module.enabled, Is.True);
            } finally {
                Object.DestroyImmediate(owner);
            }
        }

        [UnityTest]
        public IEnumerator RewardAndAppOpenKeepTheirCloseGates() {
            var previews = EditorPlaceholders.Installed;
            var listener = new Listener();
            previews.ShowFullScreen(typeof(ToolkitViewTests), AdFormat.Rewarded, listener);
            yield return null;
            yield return null;
            var root = GameObject.Find("Ad Placeholder");
            try {
                var tree = root.GetComponent<UIDocument>().rootVisualElement;
                var close = tree.Q<Button>("close");
                Assert.That(close.enabledSelf, Is.False);
                Click(close);
                Assert.That(listener.closed, Is.Zero);
                var pause = tree.Q<Button>("pause");
                Click(pause);
                var before = close.text;
                yield return new WaitForSecondsRealtime(1.1f);
                Assert.That(close.text, Is.EqualTo(before), "Paused time must not earn the reward");
                Click(pause);
                yield return new WaitForSecondsRealtime(5.1f);
                Assert.That(close.enabledSelf, Is.True);
                Assert.That(tree.Q("end-card").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(listener.rewarded, Is.Zero, "The reward is delivered when the show closes");
                Click(close);
                yield return null;
                Assert.That(listener.rewarded, Is.EqualTo(1));
                Assert.That(listener.closed, Is.EqualTo(1));
            } finally {
                if (root) Object.DestroyImmediate(root);
            }
            listener = new Listener();
            previews.ShowFullScreen(typeof(ToolkitViewTests), AdFormat.AppOpen, listener);
            yield return null;
            yield return null;
            root = GameObject.Find("Ad Placeholder");
            try {
                var close = root.GetComponent<UIDocument>().rootVisualElement.Q<Button>("close");
                Assert.That(close.enabledSelf, Is.False);
                yield return new WaitForSecondsRealtime(2.1f);
                Assert.That(close.enabledSelf, Is.True);
                Click(close);
                yield return null;
                Assert.That(listener.closed, Is.EqualTo(1));
                Assert.That(listener.rewarded, Is.Zero);
            } finally {
                if (root) Object.DestroyImmediate(root);
            }
        }

        [UnityTest]
        public IEnumerator DestroyingAnOpenAdClosesOnceWithoutReward() {
            var listener = new Listener();
            EditorPlaceholders.Installed.ShowFullScreen(typeof(ToolkitViewTests), AdFormat.RewardedInterstitial, listener);
            yield return null;
            Object.Destroy(GameObject.Find("Ad Placeholder"));
            yield return null;
            Assert.That(listener.displayed, Is.EqualTo(1));
            Assert.That(listener.closed, Is.EqualTo(1));
            Assert.That(listener.rewarded, Is.Zero);
        }

        private static IEnumerator ExerciseViews() {
            var before = Resources.FindObjectsOfTypeAll<PanelSettings>().Length;
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            var previews = EditorPlaceholders.Installed;
            GameObject fullScreen = null;
            try {
                previews.ShowBanner(typeof(ToolkitViewTests), settings.Formats.Banner);
                previews.ShowMRec(typeof(ToolkitViewTests), settings.Formats.MRec);
                AdsDebugger.Show();
                var listener = new Listener();
                previews.ShowFullScreen(typeof(ToolkitViewTests), AdFormat.Interstitial, listener);
                yield return null;
                yield return null;
                foreach (var name in new[] { "Banner Placeholder", "MRec Placeholder", nameof(AdsDebugger), "Ad Placeholder" }) {
                    var view = GameObject.Find(name);
                    Assert.That(view, Is.Not.Null, name);
                    Assert.That(view.GetComponentsInChildren<UnityEngine.UI.Selectable>(), Is.Empty);
                    Assert.That(view.GetComponentsInChildren<UnityEngine.UI.GraphicRaycaster>(), Is.Empty);
                    Assert.That(view.GetComponent<Canvas>(), Is.Null);
                    var document = view.GetComponent<UIDocument>();
                    Assert.That(document.panelSettings.themeStyleSheet, Is.Not.Null);
                    Assert.That(document.rootVisualElement.panel, Is.Not.Null);
                    var expectedOrder = name == nameof(AdsDebugger) ? 25000 : AdsEditorLayers.OverGame;
                    Assert.That(document.panelSettings.sortingOrder, Is.EqualTo(expectedOrder));
                    if (name == nameof(AdsDebugger)) continue;
                    var button = document.rootVisualElement.Q<Button>("install");
                    var clicks = 0;
                    button.clicked += () => ++clicks;
                    Click(button);
                    Assert.That(clicks, Is.EqualTo(1), name + " CTA must receive Toolkit pointer events");
                }
                fullScreen = GameObject.Find("Ad Placeholder");
                Click(fullScreen.GetComponent<UIDocument>().rootVisualElement.Q<Button>("close"));
                yield return null;
                Assert.That(listener.closed, Is.EqualTo(1));
                Assert.That(listener.rewarded, Is.Zero);
                var debugger = GameObject.Find(nameof(AdsDebugger)).GetComponent<UIDocument>();
                Click(debugger.rootVisualElement.Q<Button>("close"));
                yield return null;
                Assert.That(AdsDebugger.IsShowing, Is.False);
                previews.HideBanner();
                previews.HideMRec();
                yield return null;
                yield return null;
                Assert.That(Resources.FindObjectsOfTypeAll<PanelSettings>().Length, Is.EqualTo(before), "Every owned panel must be released");
            } finally {
                previews.HideBanner();
                previews.HideMRec();
                AdsDebugger.Hide();
                if (fullScreen) Object.DestroyImmediate(fullScreen);
                Object.DestroyImmediate(settings);
            }
        }

        // Exercises Toolkit's pointer capture and Button clickable, without opening an advertiser's site.
        private static void Click(Button button) {
            var position = button.worldBound.center;
            if (button.enabledInHierarchy) {
                var picked = button.panel.Pick(position);
                Assert.That(picked == button || (picked != null && button.Contains(picked)), Is.True,
                    $"{button.name}: visible pointer target at {button.worldBound}, picked {picked?.name}");
            }
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 0, mousePosition = position })) button.SendEvent(down);
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, button = 0, mousePosition = position })) button.SendEvent(up);
        }

        private sealed class Listener : IAdShowListener {
            internal int displayed;
            internal int closed;
            internal int rewarded;
            public void OnDisplayed() { ++displayed; }
            public void OnClosed() { ++closed; }
            public void OnRewarded() { ++rewarded; }
            public void OnFailed(in AdError error) { Assert.Fail(error.ToString()); }
        }
    }
}