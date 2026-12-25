using System;
using System.Linq;
using NUnit.Framework;
using System.IO;
using UnityEditor;
using UnityEngine;
using RiseOn.Ads.Editor;
using RiseOn.Core.Editor;

namespace RiseOn.Ads.Tests {
    public sealed class AdsAiRootTests {
        [Test] public void StartupRegistersExecutableActionsExactlyOnce() {
            var actions = IssueService.DescribeActions("ads");
            Assert.That(actions.Count(action => action.id == "ads.settings.sorting_order"), Is.EqualTo(1));
            Assert.That(actions.GroupBy(action => action.id, StringComparer.OrdinalIgnoreCase).All(group => group.Count() == 1), Is.True);
            foreach (var id in new[] { "ads.admob.nextgen.set", "ads.levelplay.EnableAdmob.set" }) Assert.That(actions.Any(action => action.id == id && action.kind == ActionKind.Mutation), Is.True, id);
            Assert.That(actions.Single(action => action.id == "ads.issue.navigation").headless, Is.False);
        }
        [Test] public void NextGenPairCommitsAtomicallyAndRepeatedApplyIsNoOp() {
            var existing = Resources.Load<ScriptableObject>("GoogleMobileAdsSettings");
            var snapshot = existing == null ? null : EditorJsonUtility.ToJson(existing);
            const string AssetPath = "Assets/Resources/GoogleMobileAdsSettings.asset";
            var created = existing == null;
            try {
                if (created) { Directory.CreateDirectory("Assets/Resources"); existing = ScriptableObject.CreateInstance<AdMobSettingsFixture>(); AssetDatabase.CreateAsset(existing, AssetPath); }
                foreach (var enabled in new[] { true, false }) {
                    var json = JsonUtility.ToJson(new AdsBoolInput { value = enabled }); var plan = IssueService.Preview("ads.admob.nextgen.set", json);
                    var result = IssueService.ApplyPlan(plan, plan.revision); Assert.That(result.status, Is.EqualTo("applied").Or.EqualTo("noOp"));
                    var serialized = new SerializedObject(existing); Assert.That(serialized.FindProperty("overrideDefaultGmaAndroidSdk").boolValue, Is.EqualTo(enabled)); Assert.That(serialized.FindProperty("selectedGmaAndroidSdk").intValue, Is.EqualTo(enabled ? 1 : 0));
                    plan = IssueService.Preview("ads.admob.nextgen.set", json); Assert.That(IssueService.ApplyPlan(plan, plan.revision).status, Is.EqualTo("noOp"));
                }
            } finally {
                if (created) AssetDatabase.DeleteAsset(AssetPath); else { EditorJsonUtility.FromJsonOverwrite(snapshot, existing); EditorUtility.SetDirty(existing); AssetDatabase.SaveAssetIfDirty(existing); }
            }
        }
        [Test] public void PriorityRejectsAnUnknownMediationAndPreviewNamesTheAsset() {
            var path = SettingsAssetUtility.FindPath<AdsSettings>("RiseOnAdsSettings");
            Assume.That(path, Is.Not.Null, "The project needs its Ads settings asset.");
            var error = Assert.Throws<ArgumentException>(() => IssueService.Preview("ads.settings.priority.set", "{\"format\":\"Rewarded\",\"platform\":\"android\",\"mediationIds\":[\"not-a-mediation\"]}"));
            Assert.That(error.Message, Does.Contain("not-a-mediation"));
            var plan = IssueService.Preview("ads.settings.sorting_order", "{\"value\":30001}");
            Assert.That(plan.changes.Select(change => (change.path, change.operation)), Is.EqualTo(new[] { (path, "update") }));
        }
        [Test] public void VendorBooleanInputCannotSilentlyBecomeFalse() {
            Assert.Throws<ArgumentException>(() => IssueService.Preview("ads.admob.nextgen.set", "{}"));
            Assert.Throws<ArgumentException>(() => IssueService.Preview("ads.admob.nextgen.set", "{\"path\":\"arbitrary\"}"));
            Assert.Throws<ArgumentException>(() => IssueService.Preview("ads.settings.sorting_order", "{}"));
        }
        [Test] public void EverySecretActionMasksPreviewAndApplyAndAuthoringIsStrict() {
            const string Secret = "audit-only-secret-never-a-real-key";
            var originals = AssetDatabase.FindAssets("t:AppLovinSettings").Select(AssetDatabase.GUIDToAssetPath).ToDictionary(path => path, path => EditorJsonUtility.ToJson(AssetDatabase.LoadMainAssetAtPath(path)));
            var seen = 0;
            try {
            foreach (var action in ProviderRegistry.Actions.OfType<ITypedCoreAction>().Where(action => ActionInput.HasSecretFields(action.InputType))) {
                seen++;
                var raw = "{\"value\":\"" + Secret + "\"}";
                var plan = IssueService.Preview(action.Descriptor.id, raw);
                var preview = JsonUtility.ToJson(plan);
                Assert.That(preview, Does.Not.Contain(Secret).And.Not.Contain(raw)); Assert.That(preview, Does.Contain("isSet"));
                var result = IssueService.ApplyPlan(plan, plan.revision);
                var output = JsonUtility.ToJson(result);
                Assert.That(output, Does.Not.Contain(Secret).And.Not.Contain(raw));
                Assert.That(JsonUtility.ToJson(IssueService.Collect(includeInfo: true)), Does.Not.Contain(Secret));
            }
            } finally {
                foreach (var path in AssetDatabase.FindAssets("t:AppLovinSettings").Select(AssetDatabase.GUIDToAssetPath)) {
                    if (!originals.TryGetValue(path, out var snapshot)) AssetDatabase.DeleteAsset(path);
                    else { var asset = AssetDatabase.LoadMainAssetAtPath(path); EditorJsonUtility.FromJsonOverwrite(snapshot, asset); EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
                }
            }
            Assert.That(seen, Is.GreaterThan(0));
            Assert.Throws<ArgumentException>(() => IssueService.Preview("ads.settings.set", "{\"unknown\":1}"));
            var assetFixture = ScriptableObject.CreateInstance<AdsSettings>();
            var input = AdsAuthoringInput.From(assetFixture);
            input.manager = new DefaultAdsManager();
            var encoded = ActionInput.Serialize(input); var parsed = ActionInput.Parse<AdsAuthoringInput>(encoded);
            Assert.That(parsed.manager, Is.TypeOf<DefaultAdsManager>());
            var token = Newtonsoft.Json.Linq.JObject.Parse(encoded);
            token["manager"]["data"]["unknownNestedMember"] = 1;
            Assert.Throws<ArgumentException>(() => IssueService.Preview("ads.settings.set", token.ToString()));
            UnityEngine.Object.DestroyImmediate(assetFixture);
        }
        [UnityEngine.TestTools.UnityTest] public System.Collections.IEnumerator MediationFailureRestoresTheCompleteSnapshot() {
            const string SettingsPath = "Assets/RiseOn/Ads/Resources/RiseOnAdsSettings.asset";
            using var guard = new RiseOn.Core.TestSupport.FileGuard(SettingsPath);
            var create = IssueService.Preview("ads.settings.create", "{}"); IssueService.ApplyPlan(create, create.revision);
            var settings = AdsSettingsProvider.Find();
            var adopt = IssueService.Preview("ads.manager.adopt", "{}"); IssueService.ApplyPlan(adopt, adopt.revision);
            // Bring a file from an older pack to the current format, which the rollback writes.
            EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings);
            var mediation = settings.Mediations.First();
            var before = EditorJsonUtility.ToJson(settings); var bytes = File.ReadAllBytes(SettingsPath);
            var jobPath = "Library/RiseOn/package-job.json";
            var previous = File.Exists(jobPath) ? File.ReadAllBytes(jobPath) : null;
            try {
                if (File.Exists(jobPath)) File.Delete(jobPath);
                Directory.CreateDirectory(jobPath); // A directory at the receipt path injects a real persistence failure.
                UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("did not start: durable job could not be saved"));
                var json = JsonUtility.ToJson(new AdsMediationUninstallInput { mediationId = mediation.Id, package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(mediation.GetType().Assembly).name });
                var plan = IssueService.Preview("ads.mediations.uninstall", json); var pending = IssueService.ApplyPlanAsync(plan, plan.revision);
                while (!pending.IsCompleted) yield return null;
                Assert.That(pending.Result.status, Is.EqualTo("partialFailure")); Assert.That(pending.Result.rollback, Is.True);
                Assert.That(EditorJsonUtility.ToJson(settings), Is.EqualTo(before)); CollectionAssert.AreEqual(bytes, File.ReadAllBytes(SettingsPath));
            } finally { if (Directory.Exists(jobPath)) Directory.Delete(jobPath); if (previous != null) File.WriteAllBytes(jobPath, previous); PackageJobs.End(); }
        }
    }
    public sealed class AdMobSettingsFixture : ScriptableObject { public bool overrideDefaultGmaAndroidSdk; public int selectedGmaAndroidSdk; }
}