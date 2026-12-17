using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RiseOn.Ads.Tests.EditMode {
    public sealed class MRecInsetTests {
        private AdsSettings settings;
        private AdsHost host;
        private AdMRecInset last;
        private int signals;
        private void Capture(AdMRecInset value) { last = value; ++signals; }

        [SetUp] public void Start() {
            AdsSdk.ResetStatics();
            settings = ScriptableObject.CreateInstance<AdsSettings>();
            settings.formats.priorities[AdFormat.MRec] = new AdPlatformValue<AdPriorityList>(new AdPriorityList("a", "b"));
            host = new AdsHost(settings);
            AdsSdk.MRecInsetChanged += Capture;
        }

        [TearDown] public void End() {
            AdsSdk.MRecInsetChanged -= Capture;
            host.Dispose();
            Object.DestroyImmediate(settings);
            AdsSdk.ResetStatics();
        }

        [Test] public void ReservesBeforeShowAndIgnoresCreativeVisibility() {
            Assert.That(last.HeightPx, Is.Zero);
            var slot = new Slot("a", 675);
            host.FinishMediation(slot, true);
            Assert.That(last.HeightPx, Is.EqualTo(675));
            var count = signals;
            Assert.That(slot.calls, Is.Zero);
            host.ShowMRec();
            host.HideMRec();
            Assert.That(slot.calls, Is.EqualTo(2));
            Assert.That(signals, Is.EqualTo(count));
            var now = default(AdMRecInset);
            void Read(AdMRecInset state) => now = state;
            AdsSdk.MRecInsetChanged += Read;
            AdsSdk.MRecInsetChanged -= Read;
            Assert.That(now, Is.EqualTo(last));
            AdsSdk.SetSuppressed(AdFormat.MRec, true);
            host.ApplySuppressed(AdFormat.MRec);
            Assert.That(last.HeightPx, Is.Zero);
            Assert.That(now.HeightPx, Is.EqualTo(675));
            AdsSdk.SetSuppressed(AdFormat.MRec, false);
            host.ApplySuppressed(AdFormat.MRec);
            Assert.That(last.HeightPx, Is.EqualTo(675));
            host.Dispose();
            Assert.That(last.HeightPx, Is.Zero);
        }

        [Test] public void SlotAndInsetUseTheSameEdgeForTheWholeSession() {
            var slot = new Slot("a", 500);
            var context = host.BeginMediation(slot);
            host.FinishMediation(slot, true);
            var original = last;
            Assert.That(original.Position, Is.EqualTo(AdScreenPosition.Bottom));
            JsonUtility.FromJsonOverwrite("{\"position\":1}", settings.Formats.MRec);
            Assert.That(settings.Formats.MRec.Position, Is.EqualTo(AdScreenPosition.Top));
            host.UpdateBannerViewport();
            host.ApplySuppressed(AdFormat.MRec);
            Assert.That(context.Formats.MRec.Position, Is.EqualTo(original.Position));
            Assert.That(last, Is.EqualTo(original));
            Assert.That(slot.calls, Is.Zero);
        }

        [Test] public void DoesNotBorrowAnotherSlotOrChangeBanner() {
            var other = new AdBannerInset(AdScreenPosition.Top, 90);
            AdsSdk.SetBannerInset(other);
            var first = new Slot("a", 0);
            host.FinishMediation(new Slot("b", 500), true);
            Assert.That(last.HeightPx, Is.EqualTo(500));
            host.FinishMediation(first, true);
            Assert.That(last.HeightPx, Is.Zero);
            host.FinishMediation(first, false);
            Assert.That(last.HeightPx, Is.EqualTo(500));
            AdsSdk.SetBannerInset(other);
            var count = signals;
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.Top, 130));
            Assert.That(signals, Is.EqualTo(count));
        }

        [TestCase(AdScreenPosition.TopLeft, true)]
        [TestCase(AdScreenPosition.Top, true)]
        [TestCase(AdScreenPosition.TopRight, true)]
        [TestCase(AdScreenPosition.BottomLeft, false)]
        [TestCase(AdScreenPosition.Bottom, false)]
        [TestCase(AdScreenPosition.BottomRight, false)]
        public void StretchedContentUsesOneInsetOnly(AdScreenPosition edge, bool top) {
            var root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            try {
                root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var parent = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
                parent.SetParent(root.transform, false);
                parent.sizeDelta = new Vector2(420, 800);
                var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
                content.SetParent(parent, false);
                Canvas.ForceUpdateCanvases();
                var corners = new Vector3[4];
                parent.GetWorldCorners(corners);
                var pixels = Mathf.Abs(corners[1].y - corners[0].y);
                Assert.That(pixels, Is.Positive);
                AdsSdk.SetMRecInset(new AdMRecInset(edge, pixels * .25f));
                var inset = content.gameObject.AddComponent<MRecInset>();
                Canvas.ForceUpdateCanvases();
                Canvas.ForceUpdateCanvases();
                Assert.That(content.anchorMin.y, Is.EqualTo(top ? 0 : .25f).Within(.001f));
                Assert.That(content.anchorMax.y, Is.EqualTo(top ? .75f : 1).Within(.001f));
                inset.enabled = false;
                Assert.That(content.anchorMin, Is.EqualTo(Vector2.zero));
                Assert.That(content.anchorMax, Is.EqualTo(Vector2.one));
                inset.enabled = true;
                Assert.That(content.rect.height / parent.rect.height, Is.EqualTo(.75f).Within(.001f));
                AdsSdk.SetMRecInset(new AdMRecInset(edge, 0));
                Assert.That(content.rect.height, Is.EqualTo(parent.rect.height).Within(.001f));
            } finally { Object.DestroyImmediate(root); }
        }

        private sealed class Slot : IAdMediationMRec, IMRecSlot {
            public string Id { get; }
            public bool IsInitialized => true;
            public float MRecHeightPx { get; }
            internal int calls;
            internal Slot(string id, float pixels) { Id = id; MRecHeightPx = pixels; }
            public void ApplyConsent(in ConsentState consent) { }
            public UniTask InitializeAsync(IAdMediationContext context, IReadOnlyCollection<AdFormat> formats, CancellationToken token) => UniTask.CompletedTask;
            public void ShowMRec() => ++calls;
            public void HideMRec() => ++calls;
            public void Dispose() { }
        }
    }
}