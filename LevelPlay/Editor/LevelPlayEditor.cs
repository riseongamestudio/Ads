using System;
using System.Collections.Generic;
using RiseOn.Ads.Editor;
using RiseOn.Consent.Editor;
using RiseOn.Core.Editor;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using System.Reflection;

namespace RiseOn.Ads.LevelPlay.Editor {
    /// <summary>
    /// LevelPlay's two settings files, drawn under the mediation: the mediation settings and the mediated network settings, under short labels with LevelPlay's words in the tooltips.<br/>
    /// Automatic initialization and its app keys are left out, as the mediation initializes LevelPlay with its own; the AdMob app ids are the project's, kept by com.riseon.consent, which writes them into the file.
    /// </summary>
    [InitializeOnLoad]
    internal static class LevelPlayEditor {
        private const string NetworkManagerMenu = "Ads Mediation/Network Manager";
        private const string NetworkManagerTip  = "The networks LevelPlay mediates: their adapters are installed and updated in LevelPlay's Network Manager (Ads Mediation > Network Manager).";

        static LevelPlayEditor() {
            ProviderRegistry.Register<EmptyActionInput>(new RiseOn.Ads.Editor.AdsExternalAction("ads.levelplay.network-manager", () => EditorApplication.ExecuteMenuItem(NetworkManagerMenu)));
            foreach (var field in new[] { "DeclareAD_IDPermission", "EnableAdapterDebug", "EnableIntegrationHelper", "EnableAdmob" }) {
                var name = field;
                ProviderRegistry.Register<AdsBoolInput>(new ActionDescriptor { id = "ads.levelplay." + name + ".set", description = "Set LevelPlay " + name, kind = ActionKind.Mutation, undo = true }, _ => null, input => SetFlag(name, input.value));
            }
            AdsSetupIssues.Register(typeof(LevelPlayMediation), Checks, InstalledIssues);
            ProviderRegistry.Register<EmptyActionInput>(new RiseOn.Ads.Editor.AdsExternalAction("ads.levelplay.settings", () => EditorApplication.ExecuteMenuItem(NetworkManagerMenu)));
            AdsEditorHooks.RegisterMediationDrawer(typeof(LevelPlayMediation), _ => {
                var mediationSettings = FindSettings(typeof(LevelPlayMediationSettingsInspector), nameof(LevelPlayMediationSettingsInspector.LevelPlayMediationSettings));
                var networkSettings = FindSettings(typeof(LevelPlayMediationNetworkSettingsInspector), nameof(LevelPlayMediationNetworkSettingsInspector.LevelPlayMediationNetworkSettings));
                if (mediationSettings == null || networkSettings == null) { if (GUILayout.Button("Open LevelPlay settings to create missing SDK files")) AdsActionUi.External("ads.levelplay.settings"); }
                else { AdsSdkSettingsGui.Draw(mediationSettings, DrawMediation); AdsSdkSettingsGui.Draw(networkSettings, DrawNetworks); }
                DrawNetworkManager();
            });

            static void DrawNetworkManager() {
                using var section = Section.Foldout("RiseOn.Ads.LevelPlay.Networks", "Networks", NetworkManagerTip, open: false, buttons: 1);
                if (section.Button(0, SdfIconType.BoxArrowUpRight, "Open LevelPlay's Network Manager")) AdsActionUi.External("ads.levelplay.network-manager");
                if (!section.Open) return;

                EditorGUILayout.LabelField("LevelPlay installs and updates its networks' adapters in its Network Manager, opened by the button on the bar.", EditorStyles.wordWrappedMiniLabel);
            }
        }

        private static IEnumerable<IssueDescriptor> Checks(object value, IReadOnlyCollection<AdFormat> formats, BuildTarget target) {
            var mediation = (LevelPlayMediation) value;
            if (string.IsNullOrWhiteSpace(mediation.appKey.ForBuildTarget(target))) yield return AdsSetupIssues.Field(mediation, nameof(LevelPlayMediation.appKey), target, "LevelPlay needs an app key for this platform.");
            foreach (var format in formats) {
                var (id, member) = format switch {
                    AdFormat.Banner => (mediation.banner, nameof(LevelPlayMediation.banner)),
                    AdFormat.MRec => (mediation.mRec, nameof(LevelPlayMediation.mRec)),
                    AdFormat.Interstitial => (mediation.interstitial, nameof(LevelPlayMediation.interstitial)),
                    AdFormat.Rewarded => (mediation.rewarded, nameof(LevelPlayMediation.rewarded)),
                    _ => (default(AdUnitId), (string) null)
                };
                if (member == null) yield return AdsSetupIssues.Navigation("ads.levelplay.format", mediation.Id + "/" + format, target, $"{mediation.Id} does not serve {format}.");
                else if (string.IsNullOrWhiteSpace(id.ForBuildTarget(target))) yield return AdsSetupIssues.Field(mediation, member, target, $"{mediation.Id}: {format} needs a unit ID.");
            }
        }

        private static IEnumerable<IssueDescriptor> InstalledIssues() {
            var settings = FindSettings(typeof(LevelPlayMediationSettingsInspector), nameof(LevelPlayMediationSettingsInspector.LevelPlayMediationSettings));
            if (settings == null) { yield return AdsSetupIssues.Navigation("ads.levelplay.settings", "settings", BuildTarget.NoTarget, "LevelPlay settings are missing; open LevelPlay settings to create them.", "ads.levelplay.settings"); yield break; }
            var autoInit = settings.GetType().GetProperty("EnableIronsourceSDKInitAPI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (autoInit?.GetValue(settings) is not bool enabled || !enabled) yield break;
            yield return AdsSetupIssues.Navigation("ads.levelplay.auto-init", "global", BuildTarget.NoTarget, "LevelPlay automatic initialization can run before consent; turn it off so RiseOn Ads owns initialization.", "ads.levelplay.disable-auto-init");
        }

        private static void DrawMediation(SerializedObject settings) {
            AdsActionUi.Toggle(settings.FindProperty("DeclareAD_IDPermission"), new GUIContent("AD_ID Permission", "Adds the AD_ID permission to the Android manifest, without which Android 13 and later give no advertising id. LevelPlay's \"Google Play Services Settings\"."), "ads.levelplay.DeclareAD_IDPermission.set");
            AdsActionUi.Toggle(settings.FindProperty("EnableAdapterDebug"), new GUIContent("Adapter Debug", "The network adapters log what they do. LevelPlay's \"Enable Adapter Debug\"."), "ads.levelplay.EnableAdapterDebug.set");
            AdsActionUi.Toggle(settings.FindProperty("EnableIntegrationHelper"), new GUIContent("Integration Helper", "LevelPlay checks every network adapter as it starts and logs what is missing. LevelPlay's \"Enable Integration Helper\"."), "ads.levelplay.EnableIntegrationHelper.set");
        }

        internal static ActionResult SetFlag(string field, bool enabled) {
            IssueService.RequireMutation();
            var asset = field == "EnableAdmob" ? FindSettings(typeof(LevelPlayMediationNetworkSettingsInspector), nameof(LevelPlayMediationNetworkSettingsInspector.LevelPlayMediationNetworkSettings)) : FindSettings(typeof(LevelPlayMediationSettingsInspector), nameof(LevelPlayMediationSettingsInspector.LevelPlayMediationSettings));
            if (asset == null) return new ActionResult { status = "notFound", errorCode = "notFound" };
            var settings = new SerializedObject(asset); var property = settings.FindProperty(field);
            if (property == null) return new ActionResult { status = "notFound", errorCode = "vendorSchemaChanged" };
            if (property.boolValue == enabled) return new ActionResult { status = "noOp" };
            Undo.RecordObject(asset, "Set LevelPlay option"); property.boolValue = enabled; settings.ApplyModifiedProperties(); AssetDatabase.SaveAssetIfDirty(asset);
            // Synchronization belongs to the action, so CLI and UI have the same cross-SDK effect.
            if (field == "EnableAdmob" && enabled) ConsentAppIdField.Sync();
            return new ActionResult { status = "applied", changed = true, undo = true };
        }

        static ScriptableObject FindSettings(Type inspector, string propertyName) {
            var property = inspector.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var type = property?.PropertyType;
            if (type == null) return null;
            foreach (var guid in AssetDatabase.FindAssets("t:" + type.Name)) if (AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), type) is ScriptableObject asset) return asset;
            return null;
        }

        private static void DrawNetworks(SerializedObject settings) {
            var admob = settings.FindProperty("EnableAdmob");
            AdsActionUi.Toggle(admob, new GUIContent("AdMob Network", "LevelPlay mediates AdMob and synchronizes the project app IDs."), "ads.levelplay.EnableAdmob.set");

            if (admob.boolValue) {
                using var indent = new EditorGUI.IndentLevelScope();
                ConsentAppIdField.Draw();
            }
        }
    }
}