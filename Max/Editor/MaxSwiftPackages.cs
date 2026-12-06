using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using RiseOn.Utils.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RiseOn.Ads.Max.Editor {
    /// <summary>
    /// AppLovin's iOS adapters name some Swift packages by versions External Dependency Manager cannot read, such as "8.2.1.0.0" and "{IOS_ADAPTER_VERSION}".<br/>
    /// With its Swift Package Manager on, its resolve throws after the export, and the Xcode project lacks the iOS libraries; through CocoaPods it never reads them.
    /// </summary>
    internal static class MaxSwiftPackages {
        private static List<string> unreadable;

        [InitializeOnLoadMethod]
        private static void Watch() {
            EditorApplication.projectChanged += () => unreadable = null;
        }

        internal static IEnumerable<SettingsIssue> Issues() {
#if ADS_MAX_SUPPORT_EDM_SPM
            if (!Google.IOSResolver.SwiftPackageManagerEnabled) yield break;

            unreadable ??= Unreadable();
            if (unreadable.Count == 0) yield break;

            yield return new SettingsIssue(BuildTarget.iOS, true, $"External Dependency Manager resolves the iOS libraries through Swift Package Manager, which cannot read the Swift package versions of {Names(unreadable)}, so the export stops without them; resolve them through CocoaPods.",
                                            "Use CocoaPods", () => Google.IOSResolver.SwiftPackageManagerEnabled = false);
#endif
            yield break;

#if ADS_MAX_SUPPORT_EDM_SPM
            static List<string> Unreadable() {
                var found = new List<string>();
                foreach (var guid in AssetDatabase.FindAssets("Dependencies t:TextAsset")) {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.EndsWith("Dependencies.xml", StringComparison.Ordinal)) continue;

                    try {
                        var versions = XDocument.Load(Path.GetFullPath(path)).Descendants("remoteSwiftPackage").Select(package => (string)package.Attribute("version"));
                        if (versions.Any(version => version != null && !Version.TryParse(version, out _))) found.Add(Owner(path));
                    } catch (Exception e) when (e is IOException or System.Xml.XmlException) {
                        Debug.LogWarning($"Ads MAX: {path} could not be read: {e.Message}");
                    }
                }

                return found.Distinct().OrderBy(name => name, StringComparer.Ordinal).ToList();

                static string Owner(string path) {
                    var parts = path.Split('/');
                    if (parts[0] == "Packages" && parts.Length > 1) return parts[1];

                    var editor = Array.LastIndexOf(parts, "Editor");
                    return editor > 0 ? parts[editor - 1] : Path.GetDirectoryName(path);
                }
            }

            static string Names(List<string> owners) {
                const string Adapter = "com.applovin.mediation.adapters.";
                var adapters = owners.Where(owner => owner.StartsWith(Adapter, StringComparison.Ordinal)).Select(owner => owner[Adapter.Length..]).ToList();
                var others   = owners.Where(owner => !owner.StartsWith(Adapter, StringComparison.Ordinal));
                return string.Join("; ", others.Append(adapters.Count > 0 ? $"AppLovin's {string.Join(", ", adapters)} adapters" : null).Where(name => name != null));
            }
#endif
        }
    }

    /// <summary>Stops an iOS build EDM's resolve would throw in after the export.</summary>
    internal sealed class MaxBuildCheck : IPreprocessBuildWithReport {
        public int callbackOrder => int.MinValue;

        public void OnPreprocessBuild(BuildReport report) {
            if (report.summary.platform is not BuildTarget.iOS) return;
            var blocking = MaxSwiftPackages.Issues().Where(issue => issue.Blocking && issue.Concerns(report.summary.platform)).Select(issue => issue.Message).ToList();
            if (blocking.Count > 0) throw new BuildFailedException("Ads MAX: fix these before building, Project Settings > RiseOn > Ads has a button for them:\n- " + string.Join("\n- ", blocking));
        }
    }
}