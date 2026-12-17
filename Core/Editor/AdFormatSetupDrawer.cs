ï»¿using System;
using RiseOn.Serialization;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Core.Editor;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Ads.Editor {
    internal static class AdFormatLayout {
        // Pick one shape for the whole IMGUI pass, even when the window is being resized.
        internal static bool StackFields(float width, float titleWidth) {
            const float MediationWidth = 96;
            const float ScrollbarAndMargins = 48;
            return width < titleWidth + Section.ButtonWidth + 2 * MediationWidth
                + AdRemoteKeyDrawer.Width + 2 * AdRemoteKeyDrawer.Gap + ScrollbarAndMargins;
        }
    }

    /// <summary>
    /// The page's Formats section: a section per format with the mediations that serve it, its Remote Config key with that pack installed, and how it shows.<br/>
    /// A map saved before the enum gained a format draws as every enum map does, with its button to take the new keys.
    /// </summary>
    [DrawerPriority(0, 0, 2)]
    internal sealed class AdFormatSetupDrawer : OdinValueDrawer<AdFormatSetup> {
        private const string Tip = "Each format: the mediations that serve it, tried left to right, with none the format off; the Remote Config key that can replace them at launch; and how it shows. "
                                 + "The mediations can split into a list per platform, the Editor playing the active build target's.";

        private const string MediationsTip = "Which mediations serve the format, tried left to right; with none the format is off.";

        private static readonly GUIContent mediations = new("Mediations", MediationsTip);

        private bool stacked;

        // Each format's settings, by the field of AdFormatSettings that holds them; the formats with nothing to set are not here.
        private static readonly Dictionary<AdFormat, string> settingsFields = new() {
            { AdFormat.Banner, nameof(AdFormatSettings.banner) }
          , { AdFormat.MRec, nameof(AdFormatSettings.mRec) }
          , { AdFormat.NativeInterstitial, nameof(AdFormatSettings.nativeInterstitial) }
          , { AdFormat.NativeAppOpen, nameof(AdFormatSettings.nativeAppOpen) }
          , { AdFormat.NativeEndCard, nameof(AdFormatSettings.nativeEndCard) }
          , { AdFormat.NativeCollapsible, nameof(AdFormatSettings.nativeCollapsible) }
        };

        // Each format's section keeps its fold on its entry of the map, so an Alt+click on Formats folds them all; the natives start folded.
        protected override void Initialize() {
            Section.Restore(Property);
            foreach (var entry in Property.Children[nameof(AdFormatSetup.priorities)].Children[nameof(EnumMap<AdFormat, AdPlatformValue<AdPriorityList>>.entries)].Children) {
                if (entry.Children[nameof(EnumMapEntry<AdFormat, AdPlatformValue<AdPriorityList>>.key)].ValueEntry.WeakSmartValue is AdFormat format) Section.Restore(entry, !format.IsNative());
            }
        }

        protected override void DrawPropertyLayout(GUIContent label) {
            using var section = Section.Foldout(Property, "Formats", Tip);
            if (!section.Open) return;

            var priorities = Property.Children[nameof(AdFormatSetup.priorities)];
            var entries    = priorities.Children[nameof(EnumMap<AdFormat, AdPlatformValue<AdPriorityList>>.entries)].Children.ToDictionary(entry => entry.Children[nameof(EnumMapEntry<AdFormat, AdPlatformValue<AdPriorityList>>.key)].ValueEntry.WeakSmartValue as AdFormat? ?? (AdFormat) (-1));
            var formats    = Enum.GetValues(typeof(AdFormat)).Cast<AdFormat>().ToList();
            if (formats.Any(format => !entries.ContainsKey(format))) {
                priorities.Draw(mediations);
                return;
            }

            var settings = Property.Tree.WeakTargets.OfType<AdsSettings>().FirstOrDefault();
            var looks = Property.Children[nameof(AdFormatSetup.settings)];
            // The bars' title column, the same on every bar so they line up: as wide as the longest format's name, its arrow included.
            var page   = EditorGUIUtility.labelWidth;
            var titles = Section.Inset + formats.Max(format => Mathf.Ceil(EditorStyles.foldout.CalcSize(new GUIContent(ChoiceFieldUtility.NameOf(format))).x));
            if (Event.current.type == EventType.Layout) stacked = AdFormatLayout.StackFields(EditorGUIUtility.currentViewWidth, titles);
            try {
                foreach (var format in formats) {
                    // The mediations on the format's bar; a format with nothing more to set is its bar alone.
                    var entry = entries[format];
                    var look  = settingsFields.TryGetValue(format, out var field) ? looks.Children[field] : null;
                    var name  = ChoiceFieldUtility.NameOf(format);
                    var selection = entry.Children[nameof(EnumMapEntry<AdFormat, AdPlatformValue<AdPriorityList>>.value)];
                    if (stacked) {
                        EditorGUIUtility.labelWidth = page;
                        using var compact = Section.Foldout(entry, name, MediationsTip);
                        if (!compact.Open) continue;
                        EditorGUIUtility.labelWidth = page - Section.Inset;
                        AdPlatformValueRows.Draw(selection, mediations);
                        if (settings) AdButtonRow.Draw(() => {
                            var line = EditorGUILayout.GetControlRect(true, EditorGUIUtility.singleLineHeight, GUILayout.MinWidth(0));
                            AdRemoteKeyDrawer.Draw(EditorGUI.PrefixLabel(line, new GUIContent("Remote key", AdRemoteKeyDrawer.Tooltip)), settings, format);
                        });
                        if (look != null) foreach (var row in look.Children) AdButtonRow.Draw(() => row.Draw());
                        continue;
                    }
                    EditorGUIUtility.labelWidth = titles;
                    using var sub = look != null
                        ? Section.Foldout(entry, name, MediationsTip, barValue: true)
                        : new Section(name, MediationsTip, barValue: true, barOnly: true);
                    // The mediations' Remote Config key at the end of the line, locked without that pack.
                    AdPlatformValueRows.DrawOnBar(selection, (rect, row) => AdPriorityListDrawer.Draw(rect, settings, () => (AdPriorityList) row.ValueEntry.WeakSmartValue, format),
                        settings ? rect => AdRemoteKeyDrawer.Draw(rect, settings, format) : null);
                    if (look == null || !sub.Open) continue;

                    // The rows under the bar keep the page's label column, narrowed by the section's inset as the section narrows its own.
                    EditorGUIUtility.labelWidth = page - Section.Inset;
                    // One value for both platforms; the empty square keeps each row's end in line with the bar's.
                    foreach (var row in look.Children) AdButtonRow.Draw(() => row.Draw());
                }
            } finally {
                EditorGUIUtility.labelWidth = page;
            }
        }
    }
}