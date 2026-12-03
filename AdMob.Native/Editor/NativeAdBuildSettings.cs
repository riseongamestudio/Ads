using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RiseOn.Ads.AdMob.Native.Editor {
    internal sealed class NativeAdBuildSettings : IPreprocessBuildWithReport {
        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report) {
            if (Issue(report.summary.platform) is { } issue) throw new BuildFailedException(issue);
        }

        internal static string Issue(BuildTarget target) {
            if (target is not BuildTarget.Android and not BuildTarget.iOS) {
                return "AdMob.Native supports Android and iOS players. Remove com.riseon.ads.admob.native for this player target; Editor preview remains available.";
            }
            if (target is not BuildTarget.Android) return null;

            var asset = Resources.Load<ScriptableObject>("GoogleMobileAdsSettings");
            if (!asset) return null;

            using var settings = new SerializedObject(asset);
            return settings.FindProperty("overrideDefaultGmaAndroidSdk").boolValue
                && settings.FindProperty("selectedGmaAndroidSdk").intValue is 1
                ? "AdMob.Native needs the Standard Android SDK; GMA Next-Gen has no classic native-ad classes. Select Standard in Assets > Google Mobile Ads > Settings."
                : null;
        }
    }
}