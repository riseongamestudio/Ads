using System;
using NUnit.Framework;
using RiseOn.Ads.Editor;

namespace RiseOn.Ads.Tests {
    public sealed class AdsSettingsPageSnapshotTests {
        [TestCase(390, 150, true)]
        [TestCase(720, 150, false)]
        [TestCase(540, 200, true)]
        public void FormatRowsRespectMediationAndRemoteKeySpace(int width, int title, bool stacked) {
            Assert.That(AdFormatLayout.StackFields(width, title), Is.EqualTo(stacked));
        }

        private sealed class Asset { internal string Value; }

        [Test] public void IdleRepaintsKeepOneFindAndOneDiagnosticCollection() {
            var asset = new Asset(); var finds = 0; var collects = 0;
            var cache = new AdsSettingsPageSnapshot<Asset, string>(() => { finds++; return asset; }, value => { collects++; return new[] { value.Value }; });
            var issues = cache.Issues(cache.Settings);
            for (var i = 0; i < 10000; i++) Assert.That(cache.Issues(cache.Settings), Is.SameAs(issues));
            Assert.That(finds, Is.EqualTo(1)); Assert.That(collects, Is.EqualTo(1));
        }

        [Test] public void ExternalEditAndAssetReplacementInvalidateTheirOwnSnapshots() {
            var asset = new Asset { Value = "before" }; var finds = 0; var collects = 0;
            var cache = new AdsSettingsPageSnapshot<Asset, string>(() => { finds++; return asset; }, value => { collects++; return new[] { value.Value }; });
            Assert.That(cache.Issues(cache.Settings)[0], Is.EqualTo("before"));
            asset.Value = "tool edit"; cache.InvalidateIssues();
            Assert.That(cache.Issues(cache.Settings)[0], Is.EqualTo("tool edit")); Assert.That(finds, Is.EqualTo(1));
            asset = new Asset { Value = "replacement" }; cache.InvalidateSettings();
            Assert.That(cache.Issues(cache.Settings)[0], Is.EqualTo("replacement")); Assert.That(finds, Is.EqualTo(2)); Assert.That(collects, Is.EqualTo(3));
        }

        [Test] public void MissingAssetIsCachedUntilCreationInvalidatesDiscovery() {
            Asset asset = null; var finds = 0;
            var cache = new AdsSettingsPageSnapshot<Asset, string>(() => { finds++; return asset; }, value => Array.Empty<string>());
            Assert.That(cache.Settings, Is.Null); Assert.That(cache.Settings, Is.Null); Assert.That(finds, Is.EqualTo(1));
            asset = new Asset(); cache.InvalidateSettings(); Assert.That(cache.Settings, Is.SameAs(asset)); Assert.That(finds, Is.EqualTo(2));
        }

        [Test] public void InvalidationOrDeactivationDuringCollectionCannotPublishStaleState() {
            var asset = new Asset(); var calls = 0; AdsSettingsPageSnapshot<Asset, string> cache = null;
            cache = new AdsSettingsPageSnapshot<Asset, string>(() => asset, value => { if (++calls == 1) cache.Clear(); return new[] { calls.ToString() }; });
            Assert.That(cache.Issues(asset)[0], Is.EqualTo("1")); Assert.That(cache.Issues(asset)[0], Is.EqualTo("2")); Assert.That(calls, Is.EqualTo(2));
            cache.Clear(); Assert.That(cache.Issues(asset)[0], Is.EqualTo("3"));
        }

        [Test] public void FailedCollectionIsNotCachedAndFullDetailsRemain() {
            var asset = new Asset(); var calls = 0;
            var cache = new AdsSettingsPageSnapshot<Asset, string>(() => asset, value => { if (++calls == 1) throw new InvalidOperationException("import"); return new[] { "Full actionable diagnostic" }; });
            Assert.Throws<InvalidOperationException>(() => cache.Issues(asset));
            Assert.That(cache.Issues(asset)[0], Is.EqualTo("Full actionable diagnostic")); Assert.That(calls, Is.EqualTo(2));
        }
    }
}