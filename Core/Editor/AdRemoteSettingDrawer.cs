using RiseOn.Core.Editor;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Ads.Editor {
    /// <summary>
    /// A manager setting on one row: the page's value, then a drop-down of the Remote Config pack's keys of the setting's type, No Remote Key first.<br/>
    /// A picked key replaces the value, which then shows dimmed; a key since removed shows as missing. Without that pack the drop-down stays, locked, saying why.
    /// </summary>
    internal sealed class AdRemoteSettingDrawer<T> : OdinValueDrawer<AdRemoteSetting<T>> {
#if ADS_SUPPORT_REMOTECONFIG
        private static readonly string keyTooltip = $"A Remote Config {(typeof(T) == typeof(bool) ? "bool" : "float")} key whose value replaces this setting; No Remote Key keeps the page's value.";
#endif

        protected override void DrawPropertyLayout(GUIContent label) {
            var rect   = EditorGUILayout.GetControlRect(label != null);
            var field  = label == null ? rect : EditorGUI.PrefixLabel(rect, AdSettingLabel.WithTooltip(label), Section.CutLabel);
            var indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            var remote = false;
            var key = KeyRect(ref field);
#if ADS_SUPPORT_REMOTECONFIG
            var id      = Property.Children[nameof(AdRemoteSetting<T>.key)].Children[nameof(AdRemoteKey.id)];
            var current = (int) id.ValueEntry.WeakSmartValue;
            remote     = current != 0;
            // The pick lands after this draw, from the drop-down's window, so the page repaints to show it.
            var window = GUIHelper.CurrentWindow;
            ChoiceFieldUtility.Value(key, AdRemoteKeys.Choices(typeof(T), current), current, picked => {
                AdsActionUi.Apply("ads.settings.remote-setting-key.set", JsonUtility.ToJson(new AdsRemotePropertyInput { propertyPath = id.UnityPropertyPath, value = picked }));
                if (window) window.Repaint();
            }, search: false);
            GUI.Label(key, new GUIContent("", keyTooltip));
#endif
            using (new EditorGUI.DisabledScope(remote)) Value(this, field);
#if !ADS_SUPPORT_REMOTECONFIG
            // After the value: the row's label draws with the control after it, and would dim with a locked one.
            AdRemoteKeyDrawer.DrawNoPack(key);
#endif
            EditorGUI.indentLevel = indent;

            // At the row's end, as wide as its names need while the value keeps the room of a few digits; narrower, the two share the row, two parts to the drop-down for one
            // to the value, so neither goes.
            static Rect KeyRect(ref Rect field) {
                const float ValueWidth = 48;
                var room  = Mathf.Max(0, field.width - AdRemoteKeyDrawer.Gap);
                var width = room >= AdRemoteKeyDrawer.Width + ValueWidth ? AdRemoteKeyDrawer.Width : room * 2 / 3;
                var key   = new Rect(field.xMax - width, field.y, width, field.height);
                field.xMax = Mathf.Max(field.x, key.x - AdRemoteKeyDrawer.Gap);
                return key;
            }

            // The page's value: a float at 0 or above, every one being seconds or a weight; or a bool.
            static void Value(AdRemoteSettingDrawer<T> context, Rect rect) {
                var entry = context.Property.Children[nameof(AdRemoteSetting<T>.value)].ValueEntry;
                EditorGUI.BeginChangeCheck();
                object next = entry.WeakSmartValue switch {
                    float number => Mathf.Max(EditorGUI.FloatField(rect, number), 0),
                    bool on      => EditorGUI.Toggle(rect, on),
                    var other    => other
                };
                if (EditorGUI.EndChangeCheck()) {
                    var propertyPath = entry.Property.UnityPropertyPath;
                    if (next is bool boolean) AdsActionUi.Apply("ads.settings.value.set", JsonUtility.ToJson(new AdsRemoteValueInput { propertyPath = propertyPath, valueType = "bool", boolValue = boolean }));
                    else if (next is float number) AdsActionUi.Apply("ads.settings.value.set", JsonUtility.ToJson(new AdsRemoteValueInput { propertyPath = propertyPath, valueType = "float", floatValue = number }));
                    context.Property.Tree.UpdateTree();
                }
            }
        }
    }

    // A private row must preserve the full label when the shared ellipsis style clips it.
    internal static class AdSettingLabel {
        internal static GUIContent WithTooltip(GUIContent label) {
            if (label == null) return null;
            var copy = new GUIContent(label);
            var name = copy.text;
            if (string.IsNullOrEmpty(name)) return copy;
            if (string.IsNullOrEmpty(copy.tooltip)) copy.tooltip = name;
            else if (copy.tooltip != name && !copy.tooltip.StartsWith(name + "\n", System.StringComparison.Ordinal))
                copy.tooltip = name + "\n" + copy.tooltip;
            return copy;
        }
    }

}