using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Serialization;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json.Linq;

namespace RiseOn.Ads.Editor {
    // One typed authoring model for every field drawn by the Ads tree. No property-path mutation API.
    [Serializable] internal sealed class AdsAuthoringInput {
        [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.Always)] public int editorSortingOrder;
        [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.Always)] public int debuggerSortingOrder;
        [SerializeReference] public IAdsManager manager;
        [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.Always)] public List<SerRef<IAdMediation>> mediations;
        [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.Always)] public AdFormatSetup formats;
        [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.Always)] public AdBreakSettings adBreak;
        internal static AdsAuthoringInput From(AdsSettings value) => new() { editorSortingOrder = value.editorSortingOrder, debuggerSortingOrder = value.debuggerSortingOrder, manager = value.manager, mediations = value.mediations, formats = value.formats, adBreak = value.adBreak };
    }
    [InitializeOnLoad] internal static class AdsAuthoringRegistration {
        static AdsAuthoringRegistration() { ProviderRegistry.Register<AdsAuthoringInput>(new AdsAuthoringAction()); }
    }
    internal sealed class AdsAuthoringAction : ICoreAction {
        public ActionDescriptor Descriptor { get; } = new() { id = "ads.settings.set", description = "Apply typed Ads authoring", kind = ActionKind.Mutation, undo = true, inputSchema = "{\"editorSortingOrder\":\"30000..30999\",\"debuggerSortingOrder\":\"20000..29999\",\"manager\":\"typed IAdsManager\",\"mediations\":\"typed mediation list\",\"formats\":\"typed AdFormatSetup\",\"adBreak\":\"typed AdBreakSettings\"}" };
        public ActionPlan Preview(string inputJson) {
            Parse(inputJson); return new ActionPlan { actionId = Descriptor.id, inputJson = inputJson, revision = Revision.Current() };
        }
        static AdsAuthoringInput Parse(string inputJson) {
            var input = ActionInput.Parse<AdsAuthoringInput>(inputJson);
            if (input == null || input.editorSortingOrder < 30000 || input.editorSortingOrder > AdsSettings.HighestEditorOrder || input.debuggerSortingOrder < 20000 || input.debuggerSortingOrder > 29999 || input.mediations == null || input.formats == null || input.adBreak?.interstitial == null || input.adBreak.rewarded == null || !(input.adBreak.interstitial.seconds >= AdBreakDefaults.ShortestSeconds) || !(input.adBreak.rewarded.seconds >= AdBreakDefaults.ShortestSeconds)) throw new ArgumentException("Provide the complete typed Ads authoring model with valid sorting orders.");
            var ids = input.mediations.Where(value => value.Value != null).Select(value => value.Value.Id).ToArray();
            if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Length) throw new ArgumentException("Mediation IDs must be unique.");
            return input;
        }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan.revision != expectedRevision || plan.revision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var input = Parse(plan.inputJson); var settings = AdsSettingsProvider.Find(); if (settings == null) return new ActionResult { status = "notFound", errorCode = "notFound" };
            if (ActionInput.Serialize(AdsAuthoringInput.From(settings)) == ActionInput.Serialize(input)) return new ActionResult { status = "noOp" };
            Undo.RecordObject(settings, "Set Ads authoring"); settings.editorSortingOrder = input.editorSortingOrder; settings.debuggerSortingOrder = input.debuggerSortingOrder; settings.manager = input.manager; settings.mediations = input.mediations; settings.formats = input.formats; settings.adBreak = input.adBreak;
            EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings); return new ActionResult { status = "applied", changed = true, undo = true };
        }
    }
}