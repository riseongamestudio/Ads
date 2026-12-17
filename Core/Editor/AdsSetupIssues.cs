using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Ads.Editor {
    /// <summary>Adapter checks collected at the top of the Ads page and by its build check.</summary>
    public static class AdsSetupIssues {
        private static readonly Dictionary<Type, Func<object, IReadOnlyCollection<AdFormat>, BuildTarget, IEnumerable<IssueDescriptor>>> mediations = new();
        private static readonly Dictionary<Type, Func<IEnumerable<IssueDescriptor>>> global = new();

        public static void Register(Type type, Func<object, IReadOnlyCollection<AdFormat>, BuildTarget, IEnumerable<IssueDescriptor>> check, Func<IEnumerable<IssueDescriptor>> installed = null) {
            mediations[type] = check;
            if (installed != null) global[type] = installed;
        }

        /// <summary>Opens the Ads page for a mediation's fields.</summary>
        public static void Open() {
            AdsSettingsProvider.Open();
        }

        public static IssueDescriptor Navigation(string rule, string subject, BuildTarget target, string message, string action = "ads.issue.navigation") {
            var issue = new IssueDescriptor(IssueDescriptor.StableId("ads", rule, subject + "/" + target), rule, IssueSeverity.Error, true, target.ToString(), message,
                fixes: new[] { new IssueFix(action, IssueFixKind.ExternalStep) });
            issue.scope = "build";
            return issue;
        }

        /// <summary>A mediation configuration error whose button opens its field on the Ads page.</summary>
        public static IssueDescriptor Field(object mediation, string member, BuildTarget target, string message) {
            var subject = mediation?.GetType().FullName ?? "mediation";
            return Navigation("ads.mediation.field", subject + "/" + member, target, message);
        }

        internal static IEnumerable<IssueDescriptor> Collect(AdsSettings settings) {
            foreach (var check in global.Values) {
                foreach (var issue in check()) yield return issue;
            }

            if (settings == null) yield break;

            foreach (var target in new[] { BuildTarget.Android, BuildTarget.iOS }) {
                foreach (var mediation in settings.Mediations) {
                    var formats = settings.PrioritiesFor(target is BuildTarget.iOS).Where(entry => entry.List != null && entry.List.MediationIds.Contains(mediation.Id)).Select(entry => entry.Format).ToArray();
                    if (formats.Length == 0 || !mediations.TryGetValue(mediation.GetType(), out var check)) continue;
                    foreach (var issue in check(mediation, formats, target)) yield return issue;
                }
            }
        }

    }
}