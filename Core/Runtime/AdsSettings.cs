using System.Collections.Generic;
using RiseOn.Serialization;
using RiseOn.Bootstrap;
using RiseOn.Core;
using Sirenix.OdinInspector;
using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>
    /// The project's ads setup, edited in Project Settings > RiseOn > Ads and kept in a Resources asset: the game's manager, the mediations, and for each format its mediations, the Remote Config key that may replace them at launch, and how it shows.
    /// </summary>
    internal sealed class AdsSettings : ScriptableObject {
        private static AdsSettings current;
        [SerializeField, SectionGroup("Sorting Order", Foldable = true, Closed = true, Tooltip = "Keep game UI below the debugger and Editor ad previews.")]
        [PropertyRange(20000, 29999), LabelText("Debugger Order")]
        [Tooltip("The UI Toolkit debugger panel order, above game UI and below native previews (20000-29999).")]
        internal int debuggerSortingOrder = 25000;

        public const string ResourceName = "RiseOnAdsSettings";

        [SerializeField, SectionGroup("Sorting Order"), LabelText("Editor Previews"), AdsEditorLayersTable]
        [Tooltip("The sorting order of every Editor ad stub and its native preview (30000-30999). Keep game canvases below it. The preview layers below share this value.")]
        [ValidateInput(nameof(HasValidEditorSortingOrder), "Editor Previews must be between 30000 and 30999.")]
        internal int editorSortingOrder = 30000;

        // Over the ads come Consent's dialogs (31000) and the device's own screens (32000), such as the page an ad opens.
        internal const int HighestEditorOrder = 30999;

        // The Editor keeps it an instance of the game's one manager class, so the page offers no type to pick; a game
        // without one has none.
        [SerializeReference, SectionReference, ShowIf("@manager != null"), LabelText("Manager")]
        [Tooltip("The project's one partial IAdsManager class, taken by the pack, with its fields.")]
        internal IAdsManager manager;

        [SerializeField, MediationList, LabelText("Mediations")]
        internal List<SerRef<IAdMediation>> mediations = new();

        // The Formats section.
        [SerializeField, HideLabel]
        internal AdFormatSetup formats = new();

        [SerializeField, SectionGroup("Ad Break", Foldable = true, Closed = true, Tooltip = "The notice before an interstitial, for the calls that pass AdBreakOptions."), InlineProperty, HideLabel]
        internal AdBreakSettings adBreak = new();

        /// <summary>The game's manager with the fields the page edited; the pack runs it.</summary>
        public IAdsManager Manager => manager;

        /// <summary>How each format shows.</summary>
        public AdFormatSettings Formats => formats.Settings;

        public IEnumerable<IAdMediation> Mediations {
            get {
                foreach (var entry in mediations) {
                    if (entry.Value != null) yield return entry.Value;
                }
            }
        }

        // The Editor's drawer edits the list in place.
        internal List<SerRef<IAdMediation>> EditableMediations => mediations;

        // Every format's lists, by the platforms each serves, for the Editor.
        internal IEnumerable<(string Platforms, AdFormat Format, AdPriorityList List)> PriorityLists {
            get {
                foreach (var (format, value) in formats.Priorities) {
                    if (value == null) continue;

                    foreach (var (platforms, list) in value.All) {
                        if (list != null) yield return (platforms, format, list);
                    }
                }
            }
        }

        // Keeps the first mediation of each id, for the Editor's fix.
        internal void RemoveExtraMediations() {
            var seen = new HashSet<string>();
            mediations.RemoveAll(entry => entry.Value != null && !seen.Add(entry.Value.Id));
        }

        /// <summary>The running platform's mediations per format, best first; in the Editor, the active build target's.</summary>
        public IEnumerable<(AdFormat Format, AdPriorityList List)> Priorities {
            get {
                foreach (var (format, value) in formats.Priorities) yield return (format, value?.Current);
            }
        }

        /// <summary>Each format's Remote Config key, the same on every platform; one other than none replaces the format's list at launch while the Remote Config pack is installed.</summary>
        public EnumMap<AdFormat, AdRemoteKey> RemoteKeys => formats.RemoteKeys;

        /// <summary>The selected platform's lists for setup validation.</summary>
        internal IEnumerable<(AdFormat Format, AdPriorityList List)> PrioritiesFor(bool isIOS) {
            foreach (var (format, value) in formats.Priorities) yield return (format, value?.ForPlatform(isIOS));
        }

        /// <summary>Whether any format has a Remote Config key.</summary>
        public bool HasRemoteKeys {
            get {
                foreach (var (_, key) in formats.RemoteKeys) {
                    if (key.Id != 0) return true;
                }

                return false;
            }
        }

        public int EditorSortingOrder => editorSortingOrder;

        internal bool HasValidEditorSortingOrder => editorSortingOrder is >= 30000 and <= HighestEditorOrder;

        /// <summary>The project's asset, or an empty setup when the project never saved one.</summary>
        public static AdsSettings Load() {
            var asset = Resources.Load<AdsSettings>(ResourceName);
            if (asset != null) return asset;
            if (current == null) { current = CreateInstance<AdsSettings>(); current.hideFlags = HideFlags.DontSave; }
            return current;
        }
    }
}