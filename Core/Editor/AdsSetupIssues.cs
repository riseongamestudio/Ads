using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Utils.Editor;
using UnityEditor;

namespace RiseOn.Ads.Editor {
    /// <summary>Adapter checks collected at the top of the Ads page and by its build check.</summary>
    public static class AdsSetupIssues {
        private static readonly Dictionary<Type, Func<object, IReadOnlyCollection<AdFormat>, BuildTarget, IEnumerable<SettingsIssue>>> mediations = new();
        private static readonly Dictionary<Type, Func<IEnumerable<SettingsIssue>>> global = new();

        public static void Register(Type type, Func<object, IReadOnlyCollection<AdFormat>, BuildTarget, IEnumerable<SettingsIssue>> check, Func<IEnumerable<SettingsIssue>> installed = null) {
            mediations[type] = check;
            if (installed != null) global[type] = installed;
        }

        /// <summary>Opens the Ads page for a mediation's fields.</summary>
        public static void Open() {
            AdsSettingsProvider.Open();
        }

        /// <summary>A mediation configuration error whose button opens its field on the Ads page.</summary>
        public static SettingsIssue Field(object mediation, string member, BuildTarget target, string message) {
            var settings = AdsSettingsProvider.Find();
            var index = settings ? settings.EditableMediations.FindIndex(entry => ReferenceEquals(entry.Value, mediation)) : -1;
            var path = index < 0 ? null : $"{nameof(AdsSettings.mediations)}.Array.data[{index}].value.{member}";
            return new SettingsIssue(target, true, message, "Edit mediation", () => {
                Open();
                if (path != null) SettingsFocus.Request(settings, path);
            }, settings, path);
        }

        internal static IEnumerable<SettingsIssue> Collect(AdsSettings settings) {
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