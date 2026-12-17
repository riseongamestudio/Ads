using System;

namespace RiseOn.Ads.Editor {
    /// <summary>Page-only snapshots. Authoring actions and build checks do not read this cache.</summary>
    internal sealed class AdsSettingsPageSnapshot<TSettings, TIssue> where TSettings : class {
        private readonly Func<TSettings> find;
        private readonly Func<TSettings, TIssue[]> collect;
        private TSettings settings;
        private TSettings issueSource;
        private TIssue[] issues;
        private bool settingsValid;
        private bool issuesValid;
        private long settingsRevision;
        private long issuesRevision;

        internal AdsSettingsPageSnapshot(Func<TSettings> find, Func<TSettings, TIssue[]> collect) {
            this.find = find ?? throw new ArgumentNullException(nameof(find));
            this.collect = collect ?? throw new ArgumentNullException(nameof(collect));
        }

        internal TSettings Settings {
            get {
                if (settingsValid) return settings;
                var revision = settingsRevision;
                var fresh = find();
                if (revision == settingsRevision) { settings = fresh; settingsValid = true; }
                return fresh;
            }
        }

        internal TIssue[] Issues(TSettings source) {
            if (issuesValid && ReferenceEquals(source, issueSource)) return issues;
            var revision = issuesRevision;
            var fresh = collect(source) ?? Array.Empty<TIssue>();
            if (revision == issuesRevision) { issueSource = source; issues = fresh; issuesValid = true; }
            return fresh;
        }

        internal void InvalidateSettings() { settingsRevision++; settingsValid = false; InvalidateIssues(); }
        internal void InvalidateIssues() { issuesRevision++; issuesValid = false; }
        internal void Clear() {
            InvalidateSettings();
            settings = null;
            issueSource = null;
            issues = null;
        }
    }
}