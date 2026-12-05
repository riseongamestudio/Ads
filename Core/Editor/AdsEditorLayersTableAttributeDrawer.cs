using RiseOn.Utils.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Ads.Editor {
    /// <summary>
    /// The Editor preview field and its layer table inside the shared Sorting Order section.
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

        protected override void DrawPropertyLayout(GUIContent label) {
            CallNextDrawer(label);
            EditorGUILayout.LabelField("Preview Layers", EditorStyles.miniBoldLabel);

            foreach (var layer in layers) {
                var order = ValueEntry.SmartValue;
                var row = EditorGUILayout.GetControlRect();
                var value = row;
                value.xMin += EditorGUIUtility.labelWidth;
                row.xMax = value.xMin - Section.LabelGap;
                GUI.Label(row, new GUIContent(layer.text, $"{layer.tooltip} Its sorting order is the configured value for every ad canvas."), Section.CutLabel);
                GUI.Label(value, order.ToString(), EditorStyles.label);
            }
        }
    }
}