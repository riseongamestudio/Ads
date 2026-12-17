using System;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;
using System.Threading.Tasks;

namespace RiseOn.Ads.Editor {
    [Serializable] public sealed class AdsBoolInput { [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.Always)] public bool value; }
    [Serializable] public sealed class AdsStringInput { [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.Always), Secret] public string value; }
    public static class AdsActionUi {
        public static ActionResult Apply(string id, string json = "{}") {
            var plan = IssueService.Preview(id, json);
            var result = IssueService.ApplyPlan(plan, plan.revision);
            if (result.status is not ("applied" or "noOp")) Debug.LogError(result.message ?? result.status);
            return result;
        }
        public static Task<ActionResult> ApplyAsync(string id, string json = "{}") {
            return IssueService.RunFromEditorAsync(id, json);
        }
        public static ActionResult External(string id) {
            var plan = IssueService.Preview(id, "{}");
            var result = IssueService.ApplyPlan(plan, plan.revision);
            return result;
        }
        public static void Toggle(SerializedProperty property, GUIContent label, string actionId, bool inverted = false) {
            EditorGUI.BeginChangeCheck();
            var value = EditorGUILayout.Toggle(label, property.boolValue != inverted);
            if (!EditorGUI.EndChangeCheck()) return;
            Apply(actionId, JsonUtility.ToJson(new AdsBoolInput { value = value != inverted }));
            property.serializedObject.Update();
        }
    }
}