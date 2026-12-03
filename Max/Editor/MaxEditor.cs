using System.Collections.Generic;
using RiseOn.Ads.Editor;
using RiseOn.Consent.Editor;
using RiseOn.Utils.Editor;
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
            AdsEditorHooks.RegisterMediationDrawer(typeof(MaxMediation), _ => {
                AdsSdkSettingsGui.Draw(AppLovinSettings.Instance, Draw);
                networks.Draw();
            });
        }

        private static IEnumerable<SettingsIssue> Checks(object value, IReadOnlyCollection<AdFormat> formats, BuildTarget target) {
            var mediation = (MaxMediation) value;
            if (ConsentBuildSettings.ChildDirected) yield return new SettingsIssue(target, true, "MAX cannot run while Child Directed is enabled in Consent settings.", "Edit Consent", () => SettingsService.OpenProjectSettings("Project/RiseOn/Consent"));
            if (string.IsNullOrWhiteSpace(AppLovinSettings.Instance.SdkKey)) yield return new SettingsIssue(target, true, "MAX needs its SDK key.", "Edit SDK key", () => Selection.activeObject = AppLovinSettings.Instance);
            foreach (var format in formats) {
                var (id, member) = format switch {
                    AdFormat.Banner => (mediation.banner, nameof(MaxMediation.banner)),
                    AdFormat.MRec => (mediation.mRec, nameof(MaxMediation.mRec)),
                    AdFormat.Interstitial => (mediation.interstitial, nameof(MaxMediation.interstitial)),
                    AdFormat.Rewarded => (mediation.rewarded, nameof(MaxMediation.rewarded)),
                    AdFormat.AppOpen => (mediation.appOpen, nameof(MaxMediation.appOpen)),
                    _ => (default(AdUnitId), (string) null)
                };
                if (member == null) yield return new SettingsIssue(target, true, $"{mediation.Id} does not serve {format}.", "Edit formats", AdsSetupIssues.Open);
                else if (string.IsNullOrWhiteSpace(id.ForBuildTarget(target))) yield return AdsSetupIssues.Field(mediation, member, target, $"{mediation.Id}: {format} needs a unit ID.");
            }
        }

        private static void Draw(SerializedObject settings) {
            EditorGUILayout.PropertyField(settings.FindProperty("sdkKey"), new GUIContent("SDK Key", "AppLovin's SDK key, from the MAX dashboard: Account > General > Keys."));
            AdsSdkSettingsGui.Toggle(settings.FindProperty("qualityServiceEnabled"), new GUIContent("Ad Review", "AppLovin's \"Enable MAX Ad Review\": AppLovin scans the creatives the game shows."));
            ConsentAppIdField.Draw();
        }
    }
}