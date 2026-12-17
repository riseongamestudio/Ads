using System;
using System.Collections.Generic;
using RiseOn.Core.Editor;
using RiseOn.Ads.AdMob.Native.Editor;
using RiseOn.Ads.Editor;
using RiseOn.Consent.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Ads.AdMob.Editor {
    /// <summary>
    /// The Google Mobile Ads settings file (Assets > Google Mobile Ads > Settings), drawn under the mediation: the project's AdMob app ids, kept by com.riseon.consent, which writes them into this file, then the file's Android options under short labels, Google's words in the tooltips.<br/>
    /// Its tracking text is left out, as com.riseon.consent writes it into Info.plist; its language is only the language of Google's own window.
    /// </summary>
    [InitializeOnLoad]
    internal static class AdMobEditor {
        // GoogleMobileAdsSettings is internal to Google's Editor assembly; its file is read by name.
        private const string SettingsResource = "GoogleMobileAdsSettings";

        private static readonly AdMobNetworks networks = new();

        static AdMobEditor() {
            ProviderRegistry.Register<AdsBoolInput>(new ActionDescriptor { id = "ads.admob.nextgen.set", description = "Set the AdMob Android SDK pair", kind = ActionKind.Mutation, undo = true }, _ => null, input => SetNextGen(input.value));
            foreach (var field in new[] { "disableOptimizeInitialization", "disableOptimizeAdLoading", "enableGradleBuildPreProcessor", "enableKotlinXCoroutinesPackagingOption" }) {
                var name = field;
                ProviderRegistry.Register<AdsBoolInput>(new ActionDescriptor { id = "ads.admob." + name + ".set", description = "Set AdMob " + name, kind = ActionKind.Mutation, undo = true }, _ => null, input => SetFlag(name, input.value));
            }
            AdsSetupIssues.Register(typeof(AdMobMediation), (_, _, _) => System.Array.Empty<IssueDescriptor>(), NativeSdkIssues);
            AdsEditorHooks.RegisterMediationDrawer(typeof(AdMobMediation), _ => {
                ConsentAppIdField.Draw("App ID");
                AdsSdkSettingsGui.Draw(Resources.Load<ScriptableObject>(SettingsResource), Draw);
                networks.Draw();
            });
        }

        private static void Draw(SerializedObject settings) {
            EditorGUILayout.LabelField("Android", EditorStyles.boldLabel);
            DrawSdk(settings);
            AdsActionUi.Toggle(settings.FindProperty("disableOptimizeInitialization"), new GUIContent("Background Init", "Initializes the SDK on a background thread. Off is Google's \"Disable initialization optimization\"."), "ads.admob.disableOptimizeInitialization.set", inverted: true);
            AdsActionUi.Toggle(settings.FindProperty("disableOptimizeAdLoading"), new GUIContent("Background Loading", "Loads ads on a background thread. Off is Google's \"Disable ad loading optimization\"."), "ads.admob.disableOptimizeAdLoading.set", inverted: true);
            AdsActionUi.Toggle(settings.FindProperty("enableGradleBuildPreProcessor"), new GUIContent("Gradle Fixes", "Google's \"Enable Gradle build pre-processor\": edits the Gradle files under Plugins/Android to fix common build errors."), "ads.admob.enableGradleBuildPreProcessor.set");
            AdsActionUi.Toggle(settings.FindProperty("enableKotlinXCoroutinesPackagingOption"), new GUIContent("Coroutines Fix", "Google's \"Enable kotlinx.coroutines packaging option\": fixes the Android build error \"2 files found with path 'META-INF/kotlinx_coroutines_core.version'\"."), "ads.admob.enableKotlinXCoroutinesPackagingOption.set");

            static void DrawSdk(SerializedObject settings) {
                var overriding = settings.FindProperty("overrideDefaultGmaAndroidSdk");
                var selected   = settings.FindProperty("selectedGmaAndroidSdk");
                var label      = new GUIContent("Next-Gen SDK", "Google's \"Upgrade to the GMA Next-Gen SDK\" on Android, for better latency and stability; off keeps the Google Mobile Ads SDK, and it can be switched back at any time.");

                EditorGUI.BeginChangeCheck();
                var nextGen = EditorGUILayout.Toggle(label, overriding.boolValue && selected.intValue is 1);
                if (!EditorGUI.EndChangeCheck()) return;

                AdsActionUi.Apply("ads.admob.nextgen.set", JsonUtility.ToJson(new AdsBoolInput { value = nextGen }));
                settings.Update();
            }
        }

        internal static ActionResult SetNextGen(bool enabled) {
            IssueService.RequireMutation();
            var asset = Resources.Load<ScriptableObject>(SettingsResource);
            if (asset == null) return new ActionResult { status = "notFound", errorCode = "notFound" };
            var settings = new SerializedObject(asset);
            var overriding = settings.FindProperty("overrideDefaultGmaAndroidSdk"); var selected = settings.FindProperty("selectedGmaAndroidSdk");
            if (overriding == null || selected == null) return new ActionResult { status = "notFound", errorCode = "vendorSchemaChanged" };
            if (overriding.boolValue == enabled && selected.intValue == (enabled ? 1 : 0)) return new ActionResult { status = "noOp" };
            Undo.RecordObject(asset, "Set AdMob Android SDK"); overriding.boolValue = enabled; selected.intValue = enabled ? 1 : 0; settings.ApplyModifiedProperties(); AssetDatabase.SaveAssetIfDirty(asset);
            return new ActionResult { status = "applied", changed = true, undo = true };
        }
        static ActionResult SetFlag(string field, bool enabled) {
            IssueService.RequireMutation();
            var asset = Resources.Load<ScriptableObject>(SettingsResource); if (asset == null) return new ActionResult { status = "notFound", errorCode = "notFound" };
            var settings = new SerializedObject(asset); var property = settings.FindProperty(field);
            if (property == null) return new ActionResult { status = "notFound", errorCode = "vendorSchemaChanged" };
            if (property.boolValue == enabled) return new ActionResult { status = "noOp" };
            Undo.RecordObject(asset, "Set AdMob option"); property.boolValue = enabled; settings.ApplyModifiedProperties(); AssetDatabase.SaveAssetIfDirty(asset); return new ActionResult { status = "applied", changed = true, undo = true };
        }

        internal static IEnumerable<IssueDescriptor> NativeSdkIssues() {
            var issue = NativeAdBuildSettings.Issue(BuildTarget.Android);
            if (issue == null) yield break;
            var asset = Resources.Load<ScriptableObject>(SettingsResource);
            yield return AdsSetupIssues.Navigation("ads.admob.native-sdk", "android", BuildTarget.Android, issue, "ads.admob.use-standard");
        }

    }
}