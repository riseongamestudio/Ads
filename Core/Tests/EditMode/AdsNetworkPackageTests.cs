using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Ads.Editor;
using RiseOn.Core.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace RiseOn.Ads.Tests {
    public sealed class AdsNetworkPackageTests {
        sealed class Catalog : AdNetworkCatalog {
            protected override string Key => "network-package-test";
            protected override string Tooltip => "test";
            protected override string LoadingText => "test";
            protected override void Load(Action<List<PackageRow>, string> done) { done(new List<PackageRow>(), null); }
            protected override void Install(IReadOnlyList<PackageRow> chosen, string what) { }
            protected override void Uninstall(IReadOnlyList<PackageRow> chosen, string what) { }
            internal Task<ActionResult> Submit(string[] add, string[] remove) { return Change(AdsNetworkPackages.ActionId, add, remove); }
        }

        [Test] public void CatalogAndActionShareGooglePolicyForSingleAndBatchOperations() {
            foreach (var name in new[] { "com.google.ads.mobile.mediation.applovin", "com.google.ads.mobile.mediation.unity" }) {
                Assert.That(AdsNetworkPackages.Supports(name), Is.True);
                Assert.DoesNotThrow(() => IssueService.Preview(AdsNetworkPackages.ActionId, ActionInput.Serialize(new PackageChangeInput { add = new[] { name + "@13.5.0" } })));
                Assert.DoesNotThrow(() => IssueService.Preview(AdsNetworkPackages.ActionId, ActionInput.Serialize(new PackageChangeInput { remove = new[] { name } })));
            }
            foreach (var name in new[] { "com.riseon.ads.admob", "com.google.ads.mobile.mediation.", "com.google.ads.mobile.mediationevil.foo", "com.other.adapter" }) {
                Assert.Throws<ArgumentException>(() => IssueService.Preview(AdsNetworkPackages.ActionId, ActionInput.Serialize(new PackageChangeInput { add = new[] { name } })));
            }
        }

        [UnityTest] public IEnumerator ActualCatalogPathUsesAsyncApplyAndReturnsTerminalFailureForTheWholeSelection() {
            var path = "Library/RiseOn/package-job.json"; var before = File.Exists(path) ? File.ReadAllBytes(path) : null;
            try {
                if (File.Exists(path)) File.Delete(path); Directory.CreateDirectory(path);
                LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("did not start: durable job could not be saved"));
                LogAssert.Expect(LogType.Error, "Package Manager did not reach the requested terminal state.");
                var pending = new Catalog().Submit(new[] { "com.google.ads.mobile.mediation.applovin@13.5.0" }, new[] { "com.google.ads.mobile.mediation.unity", "com.google.ads.mobile.mediation.meta" });
                while (!pending.IsCompleted) yield return null;
                Assert.That(pending.Result.status, Is.EqualTo("partialFailure")); Assert.That(pending.Result.errorCode, Is.EqualTo("packageJobFailed"));
                Assert.That(PackageJobs.IsRunning, Is.False);
            } finally { if (Directory.Exists(path)) Directory.Delete(path); if (before != null) File.WriteAllBytes(path, before); PackageJobs.End(); }
        }
    }
}