using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RiseOn.Ads.Tests.PlayMode {
    public class EditorBannerTests {
        [UnityTest, UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
        public IEnumerator PlaceholderAndHostShareTheSimulatedHeight() {
            AdsSdk.ResetStatics();
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            settings.formats.priorities[AdFormat.Banner] = new AdPlatformValue<AdPriorityList>(new AdPriorityList("preview"));
            var host = new AdsHost(settings);
            var mediation = new Mediation();
            var context = host.BeginMediation(mediation);
            host.FinishMediation(mediation, true);
            var standIn = new EditorStandIn(mediation, context);
            var snapshot = default(AdBannerInset);
            System.Action<AdBannerInset> capture = value => snapshot = value;
            AdsSdk.BannerInsetChanged += capture;
            try {
                foreach (var adaptive in new[] { true, false }) {
                    JsonUtility.FromJsonOverwrite("{\"adaptive\":" + (adaptive ? "true" : "false") + "}", settings.Formats.Banner);
                    standIn.RefreshBanner();
                    standIn.ShowBanner();
                    Canvas.ForceUpdateCanvases();
                    var root = GameObject.Find("Banner Placeholder");
                    Assert.That(root, Is.Not.Null);
                    var slot = (RectTransform) root.transform.GetChild(0).GetChild(0);
                    var corners = new Vector3[4];
                    slot.GetWorldCorners(corners);
                    var pixels = Mathf.Abs(RectTransformUtility.WorldToScreenPoint(null, corners[1]).y - RectTransformUtility.WorldToScreenPoint(null, corners[0]).y);
                    Assert.That(snapshot.HeightPx, Is.GreaterThan(0));
                    Assert.That(pixels, Is.EqualTo(snapshot.HeightPx).Within(.01f));
                    standIn.HideBanner();
                    yield return null;
                }
            } finally {
                standIn.HideBanner();
                host.Dispose();
                AdsSdk.BannerInsetChanged -= capture;
                Object.DestroyImmediate(settings);
            }
        }

        [UnityTest]
        public IEnumerator MRecInsetMatchesTheRenderedPlaceholderBeforeShowAndAfterHide() {
            AdsSdk.ResetStatics();
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            settings.formats.priorities[AdFormat.MRec] = new AdPlatformValue<AdPriorityList>(new AdPriorityList("preview"));
            using var host = new AdsHost(settings);
            settings.mediations.Add(new RiseOn.Serialization.SerRef<IAdMediation>(new Mediation()));
            var snapshot = default(AdMRecInset);
            void Capture(AdMRecInset value) => snapshot = value;
            AdsSdk.MRecInsetChanged += Capture;
            try {
                var boot = host.InitializeAsync(default, CancellationToken.None);
                yield return boot.ToCoroutine();
                Assert.That(snapshot.HeightPx, Is.Positive);
                var beforeShow = snapshot;
                host.ShowMRec();
                yield return null;
                Canvas.ForceUpdateCanvases();
                var root = GameObject.Find("MRec Placeholder");
                Assert.That(root, Is.Not.Null);
                var slot = (RectTransform)root.transform.GetChild(0).GetChild(0);
                var corners = new Vector3[4];
                slot.GetWorldCorners(corners);
                Assert.That(Mathf.Abs(corners[1].y - corners[0].y), Is.EqualTo(snapshot.HeightPx).Within(.01f));
                // Use the actual scaled safe-area parent of the simulated MRec.
                var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
                content.SetParent(slot.parent, false);
                content.gameObject.AddComponent<MRecInset>();
                Canvas.ForceUpdateCanvases();
                var contentCorners = new Vector3[4];
                content.GetWorldCorners(contentCorners);
                Assert.That(contentCorners[0].y, Is.EqualTo(corners[1].y).Within(.01f),
                    "The content and MRec must meet at the same screen pixel.");
                host.HideMRec();
                yield return null;
                Assert.That(snapshot, Is.EqualTo(beforeShow));
            } finally {
                host.HideMRec();
                AdsSdk.MRecInsetChanged -= Capture;
                host.Dispose();
                Object.DestroyImmediate(settings);
            }
        }

        private sealed class Mediation : IAdMediationBanner, IAdMediationMRec {
            public void ShowMRec() { }
            public void HideMRec() { }
            public string Id => "preview";
            public bool IsInitialized => true;
            public UniTask InitializeAsync(IAdMediationContext context, IReadOnlyCollection<AdFormat> formats, CancellationToken token) => UniTask.CompletedTask;
            public void ApplyConsent(in ConsentState state) { }
            public void RefreshBanner() { }
            public void ShowBanner() { }
            public void HideBanner() { }
            public void Dispose() { }
        }
    }
}