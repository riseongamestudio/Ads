using System.Collections.Generic;
using RiseOn.Ads.Editor;
using RiseOn.Consent.Editor;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Ads.Max.Editor {
    /// <summary>
    /// The AppLovin settings file, drawn under the mediation: the SDK key, Ad Review, and the AdMob app ids its Google adapter needs, the project's, kept by com.riseon.consent, which writes them into the file.<br/>
    /// MAX's own consent flow, set in its Integration Manager, stays off: com.riseon.consent stops the build while it is on.
    /// </summary>
    [InitializeOnLoad]
    internal static class MaxEditor {
        private static readonly MaxNetworks networks = new();

        static MaxEditor() {
            AdsSetupIssues.Register(typeof(MaxMediation), Checks, MaxSwiftPackages.Issues);
            ProviderRegistry.Register<AdsStringInput>(new ActionDescriptor { id = "ads.max.sdk-key.set", description = "Set the MAX SDK key", kind = ActionKind.Mutation, sideEffects = "Changes the AppLovin settings asset", undo = true }, input => string.IsNullOrWhiteSpace(input.value) ? "SDK key is required." : null, input => SetSdkKey(input.value));
            ProviderRegistry.Register<AdsBoolInput>(new ActionDescriptor { id = "ads.max.ad-review.set", description = "Set MAX Ad Review", kind = ActionKind.Mutation, sideEffects = "Changes the AppLovin settings asset", undo = true }, _ => null, input => SetFlag("qualityServiceEnabled", input.value));
            ProviderRegistry.Register<EmptyActionInput>(new AdsExternalAction("ads.max.settings", () => EditorApplication.ExecuteMenuItem("AppLovin/Integration Manager")));
            ProviderRegistry.Register<EmptyActionInput>(new AdsExternalAction("ads.max.network-manager", () => EditorApplication.ExecuteMenuItem("AppLovin/Integration Manager")));
            AdsEditorHooks.RegisterMediationDrawer(typeof(MaxMediation), _ => {
                var settings = FindSettings();
                if (settings == null) { if (GUILayout.Button("Open MAX Integration Manager to create settings")) AdsActionUi.External("ads.max.settings"); }
                else AdsSdkSettingsGui.Draw(settings, Draw);
                networks.Draw();
            });
        }

        private static IEnumerable<IssueDescriptor> Checks(object value, IReadOnlyCollection<AdFormat> formats, BuildTarget target) {
            var mediation = (MaxMediation) value;
            if (ConsentBuildSettings.ChildDirected) yield return AdsSetupIssues.Navigation("ads.max.consent", "child-directed", target, "MAX cannot run while Child Directed is enabled in Consent settings.");
            var appLovin = FindSettings();
            if (appLovin == null) { yield return AdsSetupIssues.Navigation("ads.max.settings", "settings", target, "MAX settings are missing; create them in MAX Integration Manager.", "ads.max.settings"); yield break; }
            if (string.IsNullOrWhiteSpace(appLovin.SdkKey)) yield return AdsSetupIssues.Navigation("ads.max.sdk-key", "sdk-key", target, "MAX needs its SDK key.", "ads.max.settings");
            foreach (var format in formats) {
                var (id, member) = format switch {
                    AdFormat.Banner => (mediation.banner, nameof(MaxMediation.banner)),
                    AdFormat.MRec => (mediation.mRec, nameof(MaxMediation.mRec)),
                    AdFormat.Interstitial => (mediation.interstitial, nameof(MaxMediation.interstitial)),
                    AdFormat.Rewarded => (mediation.rewarded, nameof(MaxMediation.rewarded)),
                    AdFormat.AppOpen => (mediation.appOpen, nameof(MaxMediation.appOpen)),
                    _ => (default(AdUnitId), (string) null)
                };
                if (member == null) yield return AdsSetupIssues.Navigation("ads.max.format", mediation.Id + "/" + format, target, $"{mediation.Id} does not serve {format}.");
                else if (string.IsNullOrWhiteSpace(id.ForBuildTarget(target))) yield return AdsSetupIssues.Field(mediation, member, target, $"{mediation.Id}: {format} needs a unit ID.");
            }
        }

        private static void Draw(SerializedObject settings) {
            var sdkKey = settings.FindProperty("sdkKey");
            var next = EditorGUILayout.DelayedTextField(new GUIContent("SDK Key", "AppLovin's SDK key, from the MAX dashboard: Account > General > Keys."), sdkKey.stringValue);
            if (next != sdkKey.stringValue) AdsActionUi.Apply("ads.max.sdk-key.set", JsonUtility.ToJson(new AdsStringInput { value = next }));
            AdsActionUi.Toggle(settings.FindProperty("qualityServiceEnabled"), new GUIContent("Ad Review", "AppLovin's \"Enable MAX Ad Review\": AppLovin scans the creatives the game shows."), "ads.max.ad-review.set");
            ConsentAppIdField.Draw();
        }

        static AppLovinSettings FindSettings() {
            foreach (var guid in AssetDatabase.FindAssets("t:AppLovinSettings")) if (AssetDatabase.LoadAssetAtPath<AppLovinSettings>(AssetDatabase.GUIDToAssetPath(guid)) is { } settings) return settings;
            return null;
        }

        static ActionResult SetSdkKey(string value) {
            IssueService.RequireMutation();
            var asset = AppLovinSettings.Instance; if (asset == null) return new ActionResult { status = "notFound", errorCode = "notFound" };
            if (asset.SdkKey == value) return new ActionResult { status = "noOp" };
            Undo.RecordObject(asset, "Set MAX SDK key"); asset.SdkKey = value; EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); return new ActionResult { status = "applied", changed = true, undo = true };
        }

        static ActionResult SetFlag(string field, bool enabled) {
            IssueService.RequireMutation();
            var asset = AppLovinSettings.Instance; if (asset == null) return new ActionResult { status = "notFound", errorCode = "notFound" };
            var settings = new SerializedObject(asset); var property = settings.FindProperty(field); if (property == null) return new ActionResult { status = "notFound", errorCode = "vendorSchemaChanged" };
            if (property.boolValue == enabled) return new ActionResult { status = "noOp" };
            Undo.RecordObject(asset, "Set MAX option"); property.boolValue = enabled; settings.ApplyModifiedProperties(); AssetDatabase.SaveAssetIfDirty(asset); return new ActionResult { status = "applied", changed = true, undo = true };
        }
    }
}