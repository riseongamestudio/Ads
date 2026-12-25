using RiseOn.Core.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Ads.Editor {
    /// <summary>The Ad Break section, with Create Own beside the empty Custom View.</summary>
    internal sealed class AdBreakSettingsDrawer : OdinValueDrawer<AdBreakSettings> {
        private static readonly GUIContent create = new("Create Own", "Copies the pack's popup (prefab, UXML and USS) into the game and uses it here. Restyle it freely, but keep every named part: any call may ask for it.");

        protected override void DrawPropertyLayout(GUIContent label) {
            foreach (var child in Property.Children) {
                if (child.Name is not nameof(AdBreakSettings.customView) || ValueEntry.SmartValue.customView != null) {
                    child.Draw();
                    continue;
                }

                EditorGUILayout.BeginHorizontal();
                child.Draw();
                var pressed = GUILayout.Button(create, GUILayout.ExpandWidth(false));
                EditorGUILayout.EndHorizontal();
                if (!pressed) continue;

                var path = EditorUtility.SaveFilePanelInProject("Own ad break popup", "AdBreak", "prefab", "A copy of the pack's popup, used in place of it.");
                if (!string.IsNullOrEmpty(path)) AdsActionUi.Apply("ads.ad_break.create_view", JsonUtility.ToJson(new AdsCreateOwnInput { path = path }));
                GUIUtility.ExitGUI();
            }
        }

        /// <summary>Copies the pack's popup to <paramref name="path"/> and selects it; the error when it cannot.</summary>
        internal static string CreateOwn(AdsSettings settings, string path) {
            IssueService.RequireMutation();
            var source = AssetDatabase.GetAssetPath(Resources.Load<AdBreakView>(AdBreakSettings.DefaultView));
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
            var layout = AssetDatabase.GetAssetPath(Resources.Load<AdBreakView>(AdBreakSettings.DefaultView).GetComponent<UIDocument>().visualTreeAsset);
            var style  = System.IO.Path.ChangeExtension(layout, ".uss");
            foreach (var (from, extension) in new[] { (style, ".uss"), (layout, ".uxml"), (source, ".prefab") }) {
                var to = System.IO.Path.ChangeExtension(path, extension);
                if (System.IO.File.Exists(to)) return $"{to} already exists. Choose another name.";
                if (!AssetDatabase.CopyAsset(from, to)) return $"Unity could not copy {from} to {to}. See the Console.";
            }

            // The copies point at each other, not at the pack's files.
            var ownLayout = System.IO.Path.ChangeExtension(path, ".uxml");
            System.IO.File.WriteAllText(ownLayout, System.IO.File.ReadAllText(ownLayout).Replace(System.IO.Path.GetFileName(style), System.IO.Path.GetFileName(System.IO.Path.ChangeExtension(path, ".uss"))));
            AssetDatabase.ImportAsset(ownLayout);
            using (var edit = new UnityEditor.PrefabUtility.EditPrefabContentsScope(path)) edit.prefabContentsRoot.GetComponent<UIDocument>().visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ownLayout);

            Undo.RecordObject(settings, "Use own ad break popup");
            settings.adBreak.customView = AssetDatabase.LoadAssetAtPath<AdBreakView>(path);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            return null;
        }
    }
}