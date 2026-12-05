using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Consent;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RiseOn.Ads.Tests.PlayMode {
    public class EditorBannerTests {
        [UnityTest, UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
        public IEnumerator PlaceholderAndHostShareTheSimulatedHeight() {
            AdsSdk.ResetStatics();
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            settings.formats.priorities[AdFormat.Banner] = new AdPlatformValue<AdPriorityList>(new AdPriorityList("preview"));
            var host = new AdsHost(settings, new UniTaskCompletionSource());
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
                    yield return null;
                    yield return null;
                    var root = GameObject.Find("Banner Placeholder");
                    Assert.That(root, Is.Not.Null);
                    var document = root.GetComponent<UIDocument>();
                    var slot = document.rootVisualElement.Q("banner-slot");
                    var pixels = slot.worldBound.height * document.panelSettings.scale;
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

        private sealed class Mediation : IAdMediationBanner {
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