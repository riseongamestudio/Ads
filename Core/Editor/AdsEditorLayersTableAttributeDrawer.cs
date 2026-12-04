using RiseOn.Utils.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Ads.Editor {
    /// <summary>
    /// The Editor Sorting Order section: the shared OS preview order on the bar, and each ad canvas using that value underneath.
    /// </summary>
    internal sealed class AdsEditorLayersTableAttributeDrawer : OdinAttributeDrawer<AdsEditorLayersTableAttribute, int> {
        private static readonly GUIContent[] layers = {
            new GUIContent("Banner, MRec", "The banner, the MRec, and every view over the game a mediation draws: the field's value.")
          , new GUIContent("Native In-Feed, MRec", "The native in-feed cells and native MRec blocks.")
          , new GUIContent("Collapsible Cover", "The ground under a chained collapsible while one ad swaps for the next.")
          , new GUIContent("Native Collapsible", "The collapsible's panel.")
          , new GUIContent("Full-Screen Cover", "The ground under a chain of full-screen ads.")
          , new GUIContent("Full-Screen Ads", "Every full-screen ad, native ones and the placeholders included.")
        };

        protected override void Initialize() {
            Section.Restore(Property, false);
        }

        protected override void DrawPropertyLayout(GUIContent label) {
            label ??= Property.Label;
            using var section = Section.Foldout(Property, label.text, label.tooltip, barValue: true);
            var entry = ValueEntry;
            EditorGUI.showMixedValue = entry.ValueState is PropertyValueState.PrimitiveValueConflict;
            EditorGUI.BeginChangeCheck();
            var value = EditorGUI.IntField(section.BarValue, entry.SmartValue);
            EditorGUI.showMixedValue = false;
            if (EditorGUI.EndChangeCheck()) entry.SmartValue = value;

            if (!section.Open) return;

            foreach (var layer in layers) {
                var order = entry.SmartValue;
                EditorGUILayout.LabelField(new GUIContent(layer.text, $"{layer.tooltip} Its sorting order is the configured value for every ad canvas."), new GUIContent(order.ToString()));
            }
        }
    }
}