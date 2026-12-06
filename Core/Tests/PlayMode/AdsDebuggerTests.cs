using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RiseOn.Ads.Tests {
    public sealed class AdsDebuggerTests {
        [UnityTest] public IEnumerator DebuggerDoesNotCreateAnEventSystemBeforeOrAfterTheGame() {
            var before = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length;
            Assert.That(before, Is.EqualTo(0), "Use an empty test scene.");
            AdsDebugger.Show(); yield return null;
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None), Is.Empty);
            var view = Object.FindAnyObjectByType<AdsDebuggerView>();
            var document = view.GetComponent<UIDocument>();
            Assert.That(document, Is.Not.Null);
            Assert.That(document.panelSettings.sortingOrder, Is.InRange(20000, 29999));
            var game = new GameObject("Game EventSystem", typeof(EventSystem)); yield return null;
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            var close = document.rootVisualElement.Query<Button>().ToList().Find(b => b.text == "Close");
            using (var submit = NavigationSubmitEvent.GetPooled()) close.SendEvent(submit);
            yield return null;
            Assert.That(AdsDebugger.IsShowing, Is.False);
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Object.Destroy(game); yield return null;
        }
    }
}