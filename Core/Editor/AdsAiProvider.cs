using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;
using System.Threading.Tasks;

namespace RiseOn.Ads.Editor {
    [InitializeOnLoad]
    internal static class AdsAiRegistration {
        static AdsAiRegistration() {
            var actions = new List<ICoreAction>();
            ProviderRegistry.Register<PackageChangeInput>(new PackageChangeAction(AdsNetworkPackages.ActionId, "Change AdMob mediation network packages", AdsNetworkPackages.Supports), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsSettingsCreateAction(), actions);
            ProviderRegistry.Register<AdsSortingInput>(new AdsSettingsSetAction(), actions);
            ProviderRegistry.Register<AdsMediationUninstallInput>(new AdsMediationUninstallAction(), actions);
            ProviderRegistry.Register<AdsPriorityInput>(new AdsPriorityAction(), actions);
            ProviderRegistry.Register<AdsRemoteKeyInput>(new AdsRemoteKeyAction(), actions);
            ProviderRegistry.Register<AdsRemotePropertyInput>(new AdsRemotePropertyAction(), actions);
            ProviderRegistry.Register<AdsRemoteValueInput>(new AdsRemoteValueAction(), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsExternalAction("ads.issue.navigation", AdsSettingsProvider.Open), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsExternalAction("ads.mediation.field", AdsSettingsProvider.Open), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsExternalAction("ads.levelplay.disable-auto-init", AdsSettingsProvider.Open), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsExternalAction("ads.admob.native-sdk", AdsSettingsProvider.Open), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsExternalAction("ads.admob.use-standard", AdsSettingsProvider.Open), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsAction("ads.manager.adopt"), actions);
            ProviderRegistry.Register<AdsCreateOwnInput>(new AdsAction("ads.manager.create_own"), actions);
            ProviderRegistry.Register<AdsCreateOwnInput>(new AdsAction("ads.ad_break.create_view"), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsAction("ads.mediations.remove_duplicates"), actions);
            ProviderRegistry.Register<AdsMoveResourcesInput>(new AdsAction("ads.settings.move-resources"), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsAction("ads.settings.clear-missing-types"), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AdsAction("ads.issue.dismiss-created"), actions);
            ProviderRegistry.Register(new AdsIssueProvider(), actions.ToArray());
        }
    }
    sealed class AdsIssueProvider : IIssueProvider {
        public string Id => "ads"; public string DisplayName => "RiseOn Ads";
        public IEnumerable<IssueDescriptor> Collect(IssueCollectContext context) => AdsSettingsProvider.Issues(AdsSettingsProvider.Find());
    }
    [Serializable] sealed class AdsSortingInput { [JsonProperty(Required = Required.Always)] public int value; }
    [Serializable] sealed class AdsCreateOwnInput { [JsonProperty(Required = Required.Always)] public string path; }
    [Serializable] sealed class AdsMoveResourcesInput { [JsonProperty(Required = Required.Always)] public string source; [JsonProperty(Required = Required.Always)] public string destination; }
    [Serializable] internal sealed class AdsMediationUninstallInput { [JsonProperty(Required = Required.Always)] public string mediationId; [JsonProperty(Required = Required.Always)] public string package; }
    [Serializable] internal sealed class AdsPriorityInput { [JsonProperty(Required = Required.Always)] public string format; [JsonProperty(Required = Required.Always)] public string platform; [JsonProperty(Required = Required.Always)] public string[] mediationIds; }
    [Serializable] internal sealed class AdsRemoteKeyInput { [JsonProperty(Required = Required.Always)] public string format; public int value; }
    [Serializable] internal sealed class AdsRemotePropertyInput { [JsonProperty(Required = Required.Always)] public string propertyPath; public int value; }
    [Serializable] internal sealed class AdsRemoteValueInput { [JsonProperty(Required = Required.Always)] public string propertyPath; [JsonProperty(Required = Required.Always)] public string valueType; public bool boolValue; public float floatValue; }
    sealed class AdsSettingsSetAction : ICoreAction {
        public ActionDescriptor Descriptor { get; } = new() { id = "ads.settings.sorting_order", description = "Set the Ads editor sorting order", kind = ActionKind.Mutation, sideEffects = "Changes the typed Ads settings sorting order", undo = true };
        public ActionPlan Preview(string inputJson) { var input = ActionInput.Parse<AdsSortingInput>(inputJson); if (input.value < 30000 || input.value > AdsSettings.HighestEditorOrder) throw new ArgumentException("value must be between 30000 and 30999."); return new() { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current(), changes = AdsSettingsProvider.PlannedChanges() }; }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan.revision != expectedRevision) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var settings = AdsSettingsProvider.Find(); if (settings == null) return new ActionResult { status = "notFound", errorCode = "notFound", message = "Ads settings asset is missing." };
            AdsSortingInput input; try { input = ActionInput.Parse<AdsSortingInput>(plan.inputJson); } catch (ArgumentException error) { return new ActionResult { status = "invalidInput", errorCode = "invalidInput", message = error.Message }; }
            if (input == null || input.value < 30000 || input.value > AdsSettings.HighestEditorOrder) return new ActionResult { status = "invalidInput", errorCode = "invalidInput", message = "value must be between 30000 and 30999." };
            if (settings.EditorSortingOrder == input.value) return new ActionResult { status = "noOp", changed = false };
            Undo.RecordObject(settings, "Set Ads editor sorting order"); var so = new SerializedObject(settings); so.FindProperty("editorSortingOrder").intValue = input.value; so.ApplyModifiedProperties(); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); return new ActionResult { status = "applied", changed = true, undo = true };
        }
    }
    sealed class AdsSettingsCreateAction : ICoreAction {
        public ActionDescriptor Descriptor { get; } = new() { id = "ads.settings.create", description = "Create Ads settings", requiresRequestId = true, kind = ActionKind.Mutation, sideEffects = "Creates one typed Ads settings asset", undo = true };
        public ActionPlan Preview(string inputJson) => new() { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current(), changes = AdsSettingsProvider.Find() == null ? AdsSettingsProvider.PlannedChanges() : new() };
        public ActionResult Apply(ActionPlan plan, string expectedRevision) { if (plan.revision != expectedRevision) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" }; if (AdsSettingsProvider.Find() != null) return new ActionResult { status = "noOp", changed = false }; AdsSettingsProvider.LoadOrCreate(); return new ActionResult { status = "applied", changed = true, undo = true }; }
    }
    sealed class AdsAction : ICoreAction {
        public ActionDescriptor Descriptor { get; }
        public AdsAction(string id) { var mutation = id is "ads.manager.adopt" or "ads.manager.create_own" or "ads.ad_break.create_view" or "ads.mediations.remove_duplicates" or "ads.settings.clear-missing-types" or "ads.issue.dismiss-created" or "ads.settings.move-resources"; Descriptor = new ActionDescriptor { id = id, requiresRequestId = id is "ads.manager.create_own" or "data.cloud.settings.create", description = mutation ? "Apply a typed Ads settings operation" : "Open the owning Ads or vendor setup step", kind = mutation ? ActionKind.Mutation : ActionKind.ExternalStep, sideEffects = mutation ? "Changes only the typed Ads settings model" : "Requires the owning vendor or editor UI", undo = mutation }; }
        public ActionPlan Preview(string inputJson) => new() { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current() };
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan.revision != expectedRevision) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var settings = AdsSettingsProvider.Find();
            if (Descriptor.id == "ads.manager.adopt") { if (settings == null) return new ActionResult { status = "notFound", errorCode = "notFound" }; AdsSettingsProvider.Adopt(settings); return new ActionResult { status = "applied", changed = true, undo = true }; }
            if (Descriptor.id == "ads.mediations.remove_duplicates") { if (settings == null) return new ActionResult { status = "notFound", errorCode = "notFound" }; Undo.RecordObject(settings, "Remove duplicate ad mediations"); settings.RemoveExtraMediations(); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); return new ActionResult { status = "applied", changed = true, undo = true }; }
            if (Descriptor.id == "ads.manager.create_own") {
                AdsCreateOwnInput input; try { input = ActionInput.Parse<AdsCreateOwnInput>(plan.inputJson); } catch (ArgumentException error) { return new ActionResult { status = "invalidInput", errorCode = "invalidInput", message = error.Message }; }
                if (input == null || !TryProjectPath(input.path, ".cs", out var path)) return new ActionResult { status = "invalidInput", errorCode = "invalidInput", message = "path must be a project-relative Assets/*.cs path outside Editor folders." };
                if (System.IO.File.Exists(path)) return new ActionResult { status = "needsInput", errorCode = "needsInput", message = "The target source already exists; choose an unused path." };
                if (!AdsSettingsProvider.CreateOwnManager(path)) return new ActionResult { status = "partialFailure", errorCode = "createFailed", message = "The manager source could not be created at the supplied path." };
                return new ActionResult { status = "applied", changed = true, requiresRecompile = true, undo = false };
            }
            if (Descriptor.id == "ads.ad_break.create_view") {
                if (settings == null) return new ActionResult { status = "notFound", errorCode = "notFound", message = "Ads settings asset is missing." };
                AdsCreateOwnInput input; try { input = ActionInput.Parse<AdsCreateOwnInput>(plan.inputJson); } catch (ArgumentException error) { return new ActionResult { status = "invalidInput", errorCode = "invalidInput", message = error.Message }; }
                if (input == null || !TryProjectPath(input.path, ".prefab", out var path)) return new ActionResult { status = "invalidInput", errorCode = "invalidInput", message = "path must be a project-relative Assets/*.prefab path outside Editor folders." };
                if (System.IO.File.Exists(path)) return new ActionResult { status = "needsInput", errorCode = "needsInput", message = "The target prefab already exists; choose an unused path." };
                var failure = AdBreakSettingsDrawer.CreateOwn(settings, path);
                return failure == null ? new ActionResult { status = "applied", changed = true, undo = false } : new ActionResult { status = "partialFailure", errorCode = "createFailed", message = failure };
            }
            if (Descriptor.id == "ads.settings.clear-missing-types") { if (settings == null) return new ActionResult { status = "notFound", errorCode = "notFound" }; Undo.RecordObject(settings, "Clear missing Ads managed references"); SerializationUtility.ClearAllManagedReferencesWithMissingTypes(settings); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); return new ActionResult { status = "applied", changed = true, undo = true }; }
            if (Descriptor.id == "ads.issue.dismiss-created") { SessionState.EraseString("RiseOn.Ads.CreatedManager"); SessionState.EraseString("RiseOn.Ads.ManagerCallers"); return new ActionResult { status = "applied", changed = true }; }
            if (Descriptor.id == "ads.settings.move-resources") {
                AdsMoveResourcesInput input; try { input = ActionInput.Parse<AdsMoveResourcesInput>(plan.inputJson); } catch (ArgumentException parseError) { return new ActionResult { status = "invalidInput", errorCode = "invalidInput", message = parseError.Message }; }
                var current = SettingsAssetUtility.FindPath<AdsSettings>(AdsSettings.ResourceName);
                var destination = SettingsAssetUtility.DefaultPath(AdsSettings.ResourceName);
                if (input == null || !string.Equals(input.source, current, StringComparison.OrdinalIgnoreCase) || !string.Equals(input.destination, destination, StringComparison.OrdinalIgnoreCase)) return new ActionResult { status = "invalidInput", errorCode = "invalidInput", message = "source must be the current settings asset and destination must be the default Resources path." };
                if (string.Equals(current, destination, StringComparison.OrdinalIgnoreCase)) return new ActionResult { status = "noOp", changed = false };
                var error = AssetDatabase.MoveAsset(current, destination);
                if (!string.IsNullOrEmpty(error)) return new ActionResult { status = "partialFailure", errorCode = "moveFailed", message = error };
                AssetDatabase.SaveAssets();
                return new ActionResult { status = "applied", changed = true, undo = false };
            }
            return new ActionResult { status = "externalStepRequired", errorCode = "externalStepRequired", message = "Open the owning Ads or vendor settings page and complete this step." };
        }

        static bool TryProjectPath(string value, string extension, out string path) {
            path = value?.Replace('\\', '/');
            if (string.IsNullOrWhiteSpace(path) || !path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) || !path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) || path.Contains("..", StringComparison.Ordinal)) return false;
            var full = System.IO.Path.GetFullPath(path).TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
            var root = System.IO.Path.GetFullPath(".").TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
            if (!full.StartsWith(root + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || path.Split('/').Any(part => part.Equals("Editor", StringComparison.OrdinalIgnoreCase))) return false;
            return true;
        }
    }
    sealed class AdsMediationUninstallAction : IAsyncCoreAction {
        public ActionDescriptor Descriptor { get; } = new() { id = "ads.mediations.uninstall", description = "Remove a mediation and its direct adapter package", kind = ActionKind.Mutation, asynchronous = true, sideEffects = "Changes Ads settings and removes the direct adapter package through Package Manager", undo = true };
        public ActionPlan Preview(string inputJson) { Parse(inputJson); return new ActionPlan { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current() }; }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) => new() { status = "unsupportedMode", errorCode = "unsupportedMode", message = "Use ApplyPlanAsync for Package Manager operations." };
        public async Task<ActionResult> ApplyAsync(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.revision != expectedRevision || plan.revision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            try {
                var input = Parse(plan.inputJson); var settings = AdsSettingsProvider.Find(); if (settings == null) return new ActionResult { status = "notFound", errorCode = "notFound" };
                var index = settings.EditableMediations.FindIndex(value => value.Value != null && value.Value.Id == input.mediationId); if (index < 0) return new ActionResult { status = "noOp" };
                var mediation = settings.EditableMediations[index].Value; if (UnityEditor.PackageManager.PackageInfo.FindForAssembly(mediation.GetType().Assembly)?.name != input.package) throw new ArgumentException("package must own the selected mediation."); var uses = settings.PriorityLists.Where(entry => entry.List != null && entry.List.MediationIds.Contains(input.mediationId)).ToList(); var snapshot = EditorJsonUtility.ToJson(settings);
                Undo.RecordObject(settings, "Uninstall ad mediation"); settings.EditableMediations.RemoveAt(index); foreach (var entry in uses) entry.List.EditableIds.Remove(input.mediationId); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings);
                var completion = new TaskCompletionSource<bool>(); PackageJobs.Change("Uninstalling " + mediation.GetType().Name, null, new[] { input.package }, worked => completion.TrySetResult(worked), rollbackAsset: settings, rollbackSnapshot: snapshot);
                var worked = await completion.Task;
                if (!worked) { EditorJsonUtility.FromJsonOverwrite(snapshot, settings); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings); return new ActionResult { status = "partialFailure", errorCode = "packageJobFailed", message = "Mediation uninstall failed; settings were restored.", rollback = true }; }
                Undo.ClearUndo(settings); return new ActionResult { status = "applied", changed = true, undo = true };
            } catch (ArgumentException error) { return new ActionResult { status = "invalidInput", errorCode = "invalidInput", message = error.Message }; }
        }
        static AdsMediationUninstallInput Parse(string json) {
            var input = ActionInput.Parse<AdsMediationUninstallInput>(json);
            if (string.IsNullOrWhiteSpace(input.mediationId) || string.IsNullOrWhiteSpace(input.package) || !input.package.StartsWith("com.riseon.ads.", StringComparison.Ordinal)) throw new ArgumentException("A mediation id and RiseOn Ads adapter package are required.");
            return input;
        }
    }

    sealed class AdsPriorityAction : ICoreAction {
        public ActionDescriptor Descriptor { get; } = new() { id = "ads.settings.priority.set", description = "Set a format's mediation priority list", kind = ActionKind.Mutation, undo = true, sideEffects = "Changes the typed Ads priority list" };
        public ActionPlan Preview(string inputJson) { Parse(inputJson); return new() { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current(), changes = AdsSettingsProvider.PlannedChanges() }; }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) { if (plan.revision != expectedRevision || plan.revision != Revision.Current()) return new() { status = "stalePlan", errorCode = "stalePlan" }; var input = Parse(plan.inputJson); var settings = AdsSettingsProvider.Find(); if (settings == null) return new() { status = "notFound", errorCode = "notFound" }; var format = (AdFormat)Enum.Parse(typeof(AdFormat), input.format, true); var value = settings.formats.Priorities[format]; var target = input.platform.Equals("ios", StringComparison.OrdinalIgnoreCase) ? value.ios : value.value; var ids = input.mediationIds ?? Array.Empty<string>(); if (target != null && target.MediationIds.SequenceEqual(ids)) return new() { status = "noOp" }; Undo.RecordObject(settings, "Set Ads mediation priority"); if (input.platform.Equals("ios", StringComparison.OrdinalIgnoreCase)) value.ios = new AdPriorityList(ids); else value.value = new AdPriorityList(ids); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings); return new() { status = "applied", changed = true, undo = true }; }
        static AdsPriorityInput Parse(string json) { var input = ActionInput.Parse<AdsPriorityInput>(json); if (!Enum.TryParse<AdFormat>(input.format, true, out var format) || !Enum.IsDefined(typeof(AdFormat), format)) throw new ArgumentException("format must be an AdFormat."); if (input.platform is not ("android" or "ios")) throw new ArgumentException("platform must be android or ios."); if (input.mediationIds == null || input.mediationIds.Any(string.IsNullOrWhiteSpace)) throw new ArgumentException("mediationIds must contain stable ids."); RequireInstalled(input.mediationIds); return input; }
        static void RequireInstalled(string[] ids) {
            var settings = AdsSettingsProvider.Find(); if (settings == null) return;
            var known = settings.EditableMediations.Where(row => row.Value != null).Select(row => row.Value.Id).ToArray();
            var unknown = ids.Where(id => !known.Contains(id, StringComparer.Ordinal)).ToArray();
            if (unknown.Length > 0) throw new ArgumentException($"No mediation in Ads settings has the id {string.Join(", ", unknown)}. Added mediations: {(known.Length == 0 ? "none" : string.Join(", ", known))}.");
        }
    }
    sealed class AdsRemoteKeyAction : ICoreAction {
        public ActionDescriptor Descriptor { get; } = new() { id = "ads.settings.remote-key.set", description = "Set a format's Remote Config key", kind = ActionKind.Mutation, undo = true, sideEffects = "Changes the typed Ads Remote Config key" };
        public ActionPlan Preview(string inputJson) { Parse(inputJson); return new() { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current(), changes = AdsSettingsProvider.PlannedChanges() }; }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) { if (plan.revision != expectedRevision || plan.revision != Revision.Current()) return new() { status = "stalePlan", errorCode = "stalePlan" }; var input = Parse(plan.inputJson); var settings = AdsSettingsProvider.Find(); if (settings == null) return new() { status = "notFound", errorCode = "notFound" }; var format = (AdFormat)Enum.Parse(typeof(AdFormat), input.format, true); if (settings.RemoteKeys[format].Id == input.value) return new() { status = "noOp" }; Undo.RecordObject(settings, "Set Ads Remote Config key"); settings.RemoteKeys[format] = new AdRemoteKey { Id = input.value }; EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings); return new() { status = "applied", changed = true, undo = true }; }
        static AdsRemoteKeyInput Parse(string json) { var input = ActionInput.Parse<AdsRemoteKeyInput>(json); if (!Enum.TryParse<AdFormat>(input.format, true, out var format) || !Enum.IsDefined(typeof(AdFormat), format) || input.value < 0) throw new ArgumentException("format and nonnegative key value are required."); return input; }
    }

    sealed class AdsRemotePropertyAction : ICoreAction {
        public ActionDescriptor Descriptor { get; } = new() { id = "ads.settings.remote-setting-key.set", description = "Set a Remote Config key on an Ads setting", kind = ActionKind.Mutation, undo = true, sideEffects = "Changes the typed Ads settings asset" };
        public ActionPlan Preview(string inputJson) { Parse(inputJson); return new() { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current(), changes = AdsSettingsProvider.PlannedChanges() }; }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) { if (plan.revision != expectedRevision || plan.revision != Revision.Current()) return new() { status = "stalePlan", errorCode = "stalePlan" }; var input = Parse(plan.inputJson); var settings = AdsSettingsProvider.Find(); if (settings == null) return new() { status = "notFound", errorCode = "notFound" }; var serialized = new SerializedObject(settings); var property = serialized.FindProperty(input.propertyPath); if (property == null || property.propertyType != SerializedPropertyType.Integer || !IsRemoteSetting(serialized, input.propertyPath, ".key.id")) return new() { status = "notFound", errorCode = "vendorSchemaChanged" }; if (property.intValue == input.value) return new() { status = "noOp" }; Undo.RecordObject(settings, "Set Ads Remote Config key"); property.intValue = input.value; serialized.ApplyModifiedProperties(); AssetDatabase.SaveAssetIfDirty(settings); return new() { status = "applied", changed = true, undo = true }; }
        internal static bool IsRemoteSetting(SerializedObject serialized, string path, string suffix) {
            if (!path.EndsWith(suffix, StringComparison.Ordinal)) return false;
            var parent = serialized.FindProperty(path.Substring(0, path.Length - suffix.Length));
            return parent != null && parent.type.StartsWith("AdRemoteSetting", StringComparison.Ordinal);
        }
        static AdsRemotePropertyInput Parse(string json) { var input = ActionInput.Parse<AdsRemotePropertyInput>(json); if (string.IsNullOrWhiteSpace(input.propertyPath) || input.value < 0) throw new ArgumentException("propertyPath and nonnegative key value are required."); return input; }
    }

    sealed class AdsRemoteValueAction : ICoreAction {
        public ActionDescriptor Descriptor { get; } = new() { id = "ads.settings.value.set", description = "Set an Ads setting value", kind = ActionKind.Mutation, undo = true, sideEffects = "Changes the typed Ads settings asset" };
        public ActionPlan Preview(string inputJson) { Parse(inputJson); return new() { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current(), changes = AdsSettingsProvider.PlannedChanges() }; }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan.revision != expectedRevision || plan.revision != Revision.Current()) return new() { status = "stalePlan", errorCode = "stalePlan" };
            var input = Parse(plan.inputJson); var settings = AdsSettingsProvider.Find(); if (settings == null) return new() { status = "notFound", errorCode = "notFound" };
            var serialized = new SerializedObject(settings); var property = serialized.FindProperty(input.propertyPath);
            if (property == null || !AdsRemotePropertyAction.IsRemoteSetting(serialized, input.propertyPath, ".value")) return new() { status = "notFound", errorCode = "vendorSchemaChanged" };
            if (input.valueType == "bool" && property.propertyType != SerializedPropertyType.Boolean || input.valueType == "float" && property.propertyType != SerializedPropertyType.Float) return new() { status = "notFound", errorCode = "vendorSchemaChanged" };
            if (input.valueType == "bool" && property.boolValue == input.boolValue || input.valueType == "float" && Mathf.Approximately(property.floatValue, input.floatValue)) return new() { status = "noOp" };
            Undo.RecordObject(settings, "Set Ads setting value"); if (input.valueType == "bool") property.boolValue = input.boolValue; else property.floatValue = input.floatValue; serialized.ApplyModifiedProperties(); AssetDatabase.SaveAssetIfDirty(settings);
            return new() { status = "applied", changed = true, undo = true };
        }
        static AdsRemoteValueInput Parse(string json) {
            var input = ActionInput.Parse<AdsRemoteValueInput>(json);
            if (string.IsNullOrWhiteSpace(input.propertyPath) || input.valueType is not ("bool" or "float") || input.valueType == "float" && (float.IsNaN(input.floatValue) || float.IsInfinity(input.floatValue))) throw new ArgumentException("propertyPath, valueType and a finite typed value are required.");
            return input;
        }
    }

    public sealed class AdsExternalAction : ICoreAction {
        readonly Action open;
        public ActionDescriptor Descriptor { get; }
        public AdsExternalAction(string id, Action open) { this.open = open; Descriptor = new ActionDescriptor { id = id, description = "Open the owning Ads settings page", kind = ActionKind.ExternalStep, headless = false, sideEffects = "Opens an editor settings page" }; }
        public ActionPlan Preview(string inputJson) => new() { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current() };
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan.revision != expectedRevision || plan.revision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            open?.Invoke(); return new ActionResult { status = "applied", changed = false, message = "The owning Ads settings page is open." };
        }
    }
}