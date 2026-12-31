using RiseOn.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RiseOn.Ads.Tests.EditMode {
    public class BannerInsetTests {
        private AdsSettings settings;
        private AdsHost host;
        private AdBannerInset snapshot;
        private Action<AdBannerInset> capture;
        private GameObject canvas;
        private RectTransform parent;
        private RectTransform content;
        private BannerInset component;

        [SetUp]
        public void SetUp() {
            AdsSdk.ResetStatics();
            settings = ScriptableObject.CreateInstance<AdsSettings>();
            settings.formats.priorities[AdFormat.Banner] = new AdPlatformValue<AdPriorityList>(new AdPriorityList("first", "second"));
            host = new AdsHost(settings);
            capture = value => snapshot = value;
            AdsSdk.BannerInsetChanged += capture;
        }

        [TearDown]
        public void TearDown() {
            if (canvas) Object.DestroyImmediate(canvas);
            host.Dispose();
            AdsSdk.BannerInsetChanged -= capture;
            AdsSdk.SetSuppressed(AdFormat.Banner, false);
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void UndefinedFormatIsRejected() {
            Assert.Throws<ArgumentException>(() => AdsSdk.SetSuppressed((AdFormat)99, true));
            Assert.Throws<ArgumentException>(() => AdsSdk.CanShow((AdFullScreenFormat)AdFormat.Banner));
        }

        [Test]
        public void SelectsPriorityBeforeCreativeAndRetainsItWhenHidden() {
            var second = new Mediation("second");
            var low = host.BeginMediation(second);
            low.ReportBannerHeight(120);
            host.FinishMediation(second, true);
            Assert.That(snapshot.HeightPx, Is.EqualTo(120));
            var first = new Mediation("first");
            var high = host.BeginMediation(first);
            high.ReportBannerHeight(180);
            host.FinishMediation(first, true);
            Assert.That(snapshot.HeightPx, Is.EqualTo(180));
            low.ReportBannerHeight(240);
            host.HideBanner();
            high.ReportLoadFailed(AdFormat.Banner, new ResultError("Load", "no fill", "high", "1"));
            Assert.That(snapshot.HeightPx, Is.EqualTo(180));
            high.ReportBannerHeight(null);
            Assert.That(snapshot.HeightPx, Is.Zero);
            high.ReportBannerHeight(180);
            AdsSdk.SetSuppressed(AdFormat.Banner, true);
            host.ApplySuppressed(AdFormat.Banner);
            Assert.That(snapshot.HeightPx, Is.Zero);
            AdsSdk.SetSuppressed(AdFormat.Banner, false);
            host.ApplySuppressed(AdFormat.Banner);
            Assert.That(snapshot.HeightPx, Is.EqualTo(180));
        }

        [Test]
        public void RejectsReplacedFailedAndDisposedContexts() {
            var mediation = new Mediation("first");
            var old = host.BeginMediation(mediation);
            var current = host.BeginMediation(mediation);
            host.FinishMediation(mediation, true);
            current.ReportBannerHeight(180);
            old.ReportBannerHeight(999);
            Assert.That(snapshot.HeightPx, Is.EqualTo(180));
            host.FinishMediation(mediation, false);
            current.ReportBannerHeight(999);
            Assert.That(snapshot.HeightPx, Is.Zero);
            host.Dispose();
            current.ReportBannerHeight(999);
            Assert.That(snapshot.HeightPx, Is.Zero);
        }

        [UnityTest, Timeout(10000)]
        public IEnumerator MarshalsWorkerReportsAndDropsQueuedViewportReports() {
            var mediation = new Mediation("first");
            var context = host.BeginMediation(mediation);
            host.FinishMediation(mediation, true);
            var thread = new Thread(() => context.ReportBannerHeight(180));
            thread.Start();
            thread.Join();
            Assert.That(snapshot.HeightPx, Is.Zero);
            // Invalidate a queued report as a viewport change does, before Unity drains its queue.
            Interlocked.Increment(ref context.revision);
            var drained = false;
            UniTask.Post(() => drained = true);
            while (!drained) yield return null;
            Assert.That(snapshot.HeightPx, Is.Zero);
            thread = new Thread(() => context.ReportBannerHeight(240));
            thread.Start();
            thread.Join();
            drained = false;
            UniTask.Post(() => drained = true);
            while (!drained) yield return null;
            Assert.That(snapshot.HeightPx, Is.EqualTo(240));
        }

        [Test]
        public void RefreshesOnPositionOrAdaptiveChangeAndPublishesOnce() {
            var mediation = new Mediation("first");
            var context = host.BeginMediation(mediation);
            mediation.Refresh = () => context.ReportBannerHeight(240);
            host.FinishMediation(mediation, true);
            context.ReportBannerHeight(180);
            JsonUtility.FromJsonOverwrite("{\"position\":0,\"adaptive\":false}", settings.Formats.Banner);
            // Choose a different position without relying on the enum's numeric order.
            JsonUtility.FromJsonOverwrite("{\"position\":" + (int) AdScreenPosition.Top + "}", settings.Formats.Banner);
            var count = 0;
            Action<AdBannerInset> listener = _ => ++count;
            AdsSdk.BannerInsetChanged += listener;
            host.UpdateBannerViewport();
            Assert.That(snapshot.Position, Is.EqualTo(AdScreenPosition.Top));
            Assert.That(snapshot.HeightPx, Is.EqualTo(240));
            Assert.That(count, Is.EqualTo(2));
            host.UpdateBannerViewport();
            Assert.That(count, Is.EqualTo(2));
            AdsSdk.BannerInsetChanged -= listener;
        }

        [Test]
        public void RefreshSkipsMediationsNotAssignedBanner() {
            var mediation = new Mediation("other");
            host.BeginMediation(mediation);
            host.FinishMediation(mediation, true);
            mediation.Refresh = () => Assert.Fail("An unassigned banner must not load on viewport changes");
            JsonUtility.FromJsonOverwrite("{\"adaptive\":false}", settings.Formats.Banner);
            host.UpdateBannerViewport();
            Assert.That(snapshot.HeightPx, Is.Zero);
        }

        [Test]
        public void ResetsStickyStateForSessionsWithoutDomainReload() {
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.Top, 180));
            AdsSdk.ResetStatics();
            var value = new AdBannerInset(AdScreenPosition.Top, 999);
            Action<AdBannerInset> listener = current => value = current;
            AdsSdk.BannerInsetChanged += listener;
            Assert.That(value.Position, Is.EqualTo(AdScreenPosition.Bottom));
            Assert.That(value.HeightPx, Is.Zero);
            AdsSdk.BannerInsetChanged -= listener;
        }

        [Test]
        public void StickySnapshotIsImmediateDeduplicatedAndUnsubscribed() {
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.TopRight, 180));
            var count = 0;
            var thread = Thread.CurrentThread.ManagedThreadId;
            Action<AdBannerInset> listener = value => {
                Assert.That(Thread.CurrentThread.ManagedThreadId, Is.EqualTo(thread));
                snapshot = value;
                ++count;
            };
            AdsSdk.BannerInsetChanged += listener;
            Assert.That(count, Is.EqualTo(1));
            Assert.That(snapshot.Position, Is.EqualTo(AdScreenPosition.TopRight));
            AdsSdk.SetBannerInset(snapshot);
            Assert.That(count, Is.EqualTo(1));
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.TopRight, 0));
            Assert.That(count, Is.EqualTo(2));
            AdsSdk.BannerInsetChanged -= listener;
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.Bottom, 20));
            Assert.That(count, Is.EqualTo(2));
        }

        [TestCase(AdScreenPosition.Top)]
        [TestCase(AdScreenPosition.TopLeft)]
        [TestCase(AdScreenPosition.TopRight)]
        [TestCase(AdScreenPosition.Bottom)]
        [TestCase(AdScreenPosition.BottomLeft)]
        [TestCase(AdScreenPosition.BottomRight)]
        public void AppliesEdgesAndZeroWithoutAccumulating(AdScreenPosition edge) {
            CreateContent();
            var height = ParentHeight();
            AdsSdk.SetBannerInset(new AdBannerInset(edge, height * .25f));
            Canvas.ForceUpdateCanvases();
            var top = edge is AdScreenPosition.Top or AdScreenPosition.TopLeft or AdScreenPosition.TopRight;
            Assert.That(content.anchorMin.y, Is.EqualTo(top ? 0 : .25f).Within(.001f));
            Assert.That(content.anchorMax.y, Is.EqualTo(top ? .75f : 1).Within(.001f));
            Canvas.ForceUpdateCanvases();
            Assert.That(content.rect.height / parent.rect.height, Is.EqualTo(.75f).Within(.001f));
            AdsSdk.SetBannerInset(new AdBannerInset(edge, 0));
            AssertStretch();
        }

        [Test]
        public void ChangesEdgeAndRestoresStretchAcrossDisableEnable() {
            CreateContent();
            var height = ParentHeight();
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.Bottom, height * .2f));
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.Top, height * .3f));
            Assert.That(content.anchorMin.y, Is.Zero);
            Assert.That(content.anchorMax.y, Is.EqualTo(.7f).Within(.001f));
            component.enabled = false;
            AssertStretch();
            Assert.That(content.drivenByObject, Is.Null);
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.BottomRight, height * .4f));
            AssertStretch();
            component.enabled = true;
            Assert.That(content.anchorMin.y, Is.EqualTo(.4f).Within(.001f));
            Assert.That(content.anchorMax.y, Is.EqualTo(1));
        }

        [Test]
        public void RespectsParentScaleAndSafeMarginAndClampsAtParentHeight() {
            CreateContent();
            // Model SafeArea's 102 pixels separately from Ads' 180 pixels.
            parent.offsetMin = new Vector2(0, 102 / canvas.GetComponent<Canvas>().scaleFactor);
            Canvas.ForceUpdateCanvases();
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.Bottom, 180));
            Assert.That(content.anchorMin.y * ParentHeight(), Is.EqualTo(180).Within(.01f));
            parent.anchorMax = new Vector2(1, .6f);
            Canvas.ForceUpdateCanvases();
            Assert.That(content.anchorMin.y * ParentHeight(), Is.EqualTo(180).Within(.01f));
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.Bottom, ParentHeight() * 2));
            Assert.That(content.anchorMin.y, Is.EqualTo(1));
            Assert.That(content.rect.height, Is.EqualTo(0).Within(.01f));
        }

        [Test]
        public void AppliesLateSnapshotWithCameraCanvasAndScaledReferenceResolution() {
            CreateContent();
            component.enabled = false;
            var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(canvas.transform, false);
            camera.orthographic = true;
            camera.orthographicSize = 5;
            camera.pixelRect = new Rect(0, 0, 720, 1280);
            var root = canvas.GetComponent<Canvas>();
            root.renderMode = RenderMode.ScreenSpaceCamera;
            root.worldCamera = camera;
            root.planeDistance = 10;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1280);
            Canvas.ForceUpdateCanvases();
            // Headless EditMode has no camera-driven canvas sizing pass.
            var canvasRect = (RectTransform) canvas.transform;
            canvasRect.sizeDelta = new Vector2(720, 1280);
            var corners = new Vector3[4];
            parent.GetWorldCorners(corners);
            var pixels = Mathf.Abs(RectTransformUtility.WorldToScreenPoint(camera, corners[1]).y - RectTransformUtility.WorldToScreenPoint(camera, corners[0]).y);
            Assert.That(pixels, Is.GreaterThan(0));
            AdsSdk.SetBannerInset(new AdBannerInset(AdScreenPosition.Top, pixels * .3f));
            component.enabled = true;
            Canvas.ForceUpdateCanvases();
            Assert.That(content.anchorMax.y, Is.EqualTo(.7f).Within(.002f));
            Assert.That(content.offsetMin, Is.EqualTo(Vector2.zero));
            Assert.That(content.offsetMax, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void RejectsInvalidPublicHeights() {
            foreach (var value in new[] { float.NaN, float.PositiveInfinity, -1f }) {
                Assert.Throws<ArgumentOutOfRangeException>(() => new AdBannerInset(AdScreenPosition.Bottom, value));
            }
        }

        private void CreateContent() {
            canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 2;
            parent = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            parent.SetParent(canvas.transform, false);
            parent.anchorMin = Vector2.zero;
            parent.anchorMax = Vector2.one;
            parent.offsetMin = parent.offsetMax = Vector2.zero;
            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(parent, false);
            Canvas.ForceUpdateCanvases();
            component = content.gameObject.AddComponent<BannerInset>();
        }

        private float ParentHeight() {
            var corners = new Vector3[4];
            parent.GetWorldCorners(corners);
            return Mathf.Abs(RectTransformUtility.WorldToScreenPoint(null, corners[1]).y - RectTransformUtility.WorldToScreenPoint(null, corners[0]).y);
        }

        private void AssertStretch() {
            Assert.That(content.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(content.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(content.offsetMin, Is.EqualTo(Vector2.zero));
            Assert.That(content.offsetMax, Is.EqualTo(Vector2.zero));
        }

        private sealed class Mediation : IAdMediationBanner {
            public string Id { get; }
            public bool IsInitialized => true;
            public Action Refresh;
            public Mediation(string id) { Id = id; }
            public UniTask InitializeAsync(IAdMediationContext context, IReadOnlyCollection<AdFormat> formats, CancellationToken cancellationToken) => UniTask.CompletedTask;
            public void ApplyConsent(in ConsentState state) { }
            public void RefreshBanner() { Refresh?.Invoke(); }
            public void ShowBanner() { }
            public void HideBanner() { }
            public void Dispose() { }
        }
    }
}