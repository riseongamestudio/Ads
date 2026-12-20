using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Ads.AdMob.Native.Editor {
    /// <summary>
    /// Headless authoring for the project-owned preview defaults and the local
    /// Google Mobile Ads SDK validation. It never opens the vendor window and
    /// never starts an ad, SDK, network or store operation.
    /// </summary>
    [InitializeOnLoad]
    internal static class NativeAdMobAiRegistration {
        static NativeAdMobAiRegistration() {
            ProviderRegistry.Register<EmptyActionInput>(new NativeAdMobSetupAction(NativeAdMobSetupAction.Create));
            ProviderRegistry.Register<EmptyActionInput>(new NativeAdMobSetupAction(NativeAdMobSetupAction.Validate));
            ProviderRegistry.Register<EmptyActionInput>(new NativeAdMobSetupAction(NativeAdMobSetupAction.UseStandard));
        }
    }

    internal sealed class NativeAdMobSetupAction : ICoreAction {
        internal const string Create = "ads.admob.native.settings.create";
        internal const string Validate = "ads.admob.native.settings.validate";
        internal const string UseStandard = "ads.admob.native.sdk.use-standard";
        internal const string SettingsFolder = "Assets/RiseOn/NativeAdMob/Resources";
        internal const string SettingsPath = SettingsFolder + "/" + NativeAdPreviewSettings.ResourceName + ".asset";
        const string GoogleSettingsResource = "GoogleMobileAdsSettings";

        public ActionDescriptor Descriptor { get; }

        internal NativeAdMobSetupAction(string id) {
            if (id is not (Create or Validate or UseStandard)) throw new ArgumentException("Unknown Native AdMob setup action.", nameof(id));
            Descriptor = new ActionDescriptor {
                id = id,
                kind = id == Validate ? ActionKind.Edit : ActionKind.Mutation,
                headless = true,
                requiresRequestId = id is Create or UseStandard,
                description = id switch {
                    Create => "Create Native AdMob Editor preview settings without replacing an existing owner",
                    Validate => "Validate Native AdMob preview settings and the local Google Mobile Ads SDK choice",
                    _ => "Select the Standard Google Mobile Ads SDK in its project-owned settings asset"
                },
                sideEffects = id switch {
                    Create => "Creates only the project-owned Native AdMob preview settings asset and Unity metadata; no vendor or native SDK calls",
                    UseStandard => "Changes only the vendor-owned Google Mobile Ads SDK selector; it never opens the vendor window or contacts a network",
                    _ => "None"
                },
                undo = id is Create or UseStandard
            };
        }

        public ActionPlan Preview(string inputJson) {
            ActionInput.Parse<EmptyActionInput>(inputJson);
            var state = State();
            var changes = new List<FileChange>();
            string warning = null;
            try {
                changes = Descriptor.id switch {
                    Create => PreviewCreate(),
                    UseStandard => PreviewUseStandard(),
                    _ => PreviewValidate()
                };
            } catch (InvalidOperationException error) {
                warning = error.Message;
            }
            return new ActionPlan {
                actionId = Descriptor.id,
                inputJson = inputJson ?? "{}",
                revision = Revision.Current(),
                preparationJson = Preparation(state, changes),
                changes = changes,
                warnings = warning == null ? Array.Empty<string>() : new[] { warning }
            };
        }

        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Descriptor.id || string.IsNullOrEmpty(expectedRevision)
                || plan.revision != expectedRevision || expectedRevision != Revision.Current())
                return Error("stalePlan", "Native AdMob authoring changed after preview. Preview again.");
            try { ActionInput.Parse<EmptyActionInput>(plan.inputJson); }
            catch (ArgumentException error) { return Error("invalidInput", error.Message); }

            var state = State();
            List<FileChange> changes;
            try {
                changes = Descriptor.id switch {
                    Create => PreviewCreate(),
                    UseStandard => PreviewUseStandard(),
                    _ => PreviewValidate()
                };
            }
            catch (InvalidOperationException error) { return Error("needsInput", error.Message); }
            if (plan.preparationJson != Preparation(state, changes) || !SameChanges(plan.changes, changes))
                return Error("stalePlan", "Native AdMob outputs changed after preview. Preview again.");

            if (Descriptor.id == Validate) {
                try { ValidateOffline(); return new ActionResult { status = "validated", changes = changes }; }
                catch (InvalidOperationException error) { return Error("needsInput", error.Message); }
            }
            if (changes.Count == 0) return new ActionResult { status = "noOp", changed = false };
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return Error("unsupportedMode", "Create Native AdMob settings outside Play mode.");
            try {
                IssueService.RequireMutation();
                if (Descriptor.id == Create) CreateAsset();
                else ApplyStandard();
                AssetDatabase.SaveAssets();
                return new ActionResult { status = "applied", changed = true, changes = Readback(changes), undo = true };
            } catch (InvalidOperationException error) { return Error("needsInput", error.Message); }
            catch (IOException error) { return Error("writeFailed", error.Message); }
            catch (UnauthorizedAccessException error) { return Error("writeFailed", error.Message); }
        }

        static List<FileChange> PreviewCreate() {
            var owners = Owners();
            if (owners.Length > 1) throw new InvalidOperationException("Keep exactly one Native AdMob preview settings asset before creating settings.");
            if (owners.Length == 1) {
                RequireProjectAsset(owners[0]);
                return new List<FileChange>();
            }
            if (File.Exists(SettingsPath) || Directory.Exists(SettingsPath) || File.Exists(SettingsPath + ".meta"))
                throw new InvalidOperationException("The Native AdMob preview settings path is occupied. Resolve it before creating settings.");
            var changes = new List<FileChange> { new(SettingsPath, "", "", "create") };
            AddMetadata(changes, SettingsPath);
            return changes.OrderBy(value => value.path, StringComparer.Ordinal).ToList();
        }

        static List<FileChange> PreviewValidate() {
            var owners = Owners();
            if (owners.Length > 1) throw new InvalidOperationException("Keep exactly one Native AdMob preview settings asset.");
            if (owners.Length == 1) {
                RequireProjectAsset(owners[0]);
                var settings = AssetDatabase.LoadAssetAtPath<NativeAdPreviewSettings>(owners[0]);
                if (settings == null) throw new InvalidOperationException("The Native AdMob preview settings owner could not be loaded.");
                using var serialized = new SerializedObject(settings);
                var order = serialized.FindProperty("sortingOrder");
                if (order == null || order.intValue < NativeAdPreviewSettings.MinimumOrder || order.intValue > NativeAdPreviewSettings.MaximumOrder)
                    throw new InvalidOperationException("Native AdMob preview order must be between 30000 and 32762.");
            }
            return new List<FileChange>();
        }

        static List<FileChange> PreviewUseStandard() {
            var asset = RequireGoogleSettings();
            using var serialized = new SerializedObject(asset);
            var overriding = serialized.FindProperty("overrideDefaultGmaAndroidSdk");
            var selected = serialized.FindProperty("selectedGmaAndroidSdk");
            if (overriding == null || selected == null)
                throw new InvalidOperationException("Native AdMob cannot update the Google Mobile Ads SDK choice. Install the supported Google Mobile Ads Unity plugin.");
            if (overriding.boolValue && selected.intValue is 0) return new List<FileChange>();
            var path = AssetDatabase.GetAssetPath(asset);
            return new List<FileChange> { new(path, Hash(path), "", "update") };
        }

        static void ValidateOffline() {
            PreviewValidate();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) return;
            var asset = RequireGoogleSettings();
            var effective = asset.GetType().GetProperty("EffectiveGmaAndroidSdk", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (effective != null) {
                if (Convert.ToInt32(effective.GetValue(asset)) is 1)
                    throw new InvalidOperationException("Native AdMob requires the Standard Google Mobile Ads SDK. Use the vendor settings action to select Standard.");
                return;
            }
            using var serialized = new SerializedObject(asset);
            var overriding = serialized.FindProperty("overrideDefaultGmaAndroidSdk");
            var selected = serialized.FindProperty("selectedGmaAndroidSdk");
            if (overriding == null || selected == null)
                throw new InvalidOperationException("Native AdMob cannot read the Google Mobile Ads SDK choice. Install the supported Google Mobile Ads Unity plugin.");
            if (overriding.boolValue && selected.intValue is 1)
                throw new InvalidOperationException("Native AdMob requires the Standard Google Mobile Ads SDK. Use the vendor settings action to select Standard.");
        }

        static void ApplyStandard() {
            var asset = RequireGoogleSettings();
            using var serialized = new SerializedObject(asset);
            var overriding = serialized.FindProperty("overrideDefaultGmaAndroidSdk");
            var selected = serialized.FindProperty("selectedGmaAndroidSdk");
            if (overriding == null || selected == null)
                throw new InvalidOperationException("Native AdMob cannot update the Google Mobile Ads SDK choice. Install the supported Google Mobile Ads Unity plugin.");
            if (overriding.boolValue && selected.intValue is 0) return;
            Undo.RecordObject(asset, "Use Standard Google Mobile Ads SDK");
            overriding.boolValue = true;
            selected.intValue = 0;
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        static ScriptableObject RequireGoogleSettings() {
            var asset = Resources.Load<ScriptableObject>(GoogleSettingsResource)
                ?? throw new InvalidOperationException("Google Mobile Ads settings are missing. Open the vendor settings page and create them.");
            RequireProjectAsset(AssetDatabase.GetAssetPath(asset));
            return asset;
        }

        static void CreateAsset() {
            var owners = Owners();
            if (owners.Length > 1) throw new InvalidOperationException("Keep exactly one Native AdMob preview settings asset.");
            if (owners.Length == 1) { RequireProjectAsset(owners[0]); return; }
            if (File.Exists(SettingsPath) || Directory.Exists(SettingsPath) || File.Exists(SettingsPath + ".meta"))
                throw new InvalidOperationException("The Native AdMob preview settings path is occupied.");
            EnsureFolder("Assets/RiseOn");
            EnsureFolder("Assets/RiseOn/NativeAdMob");
            EnsureFolder(SettingsFolder);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<NativeAdPreviewSettings>(), SettingsPath);
            if (AssetDatabase.LoadAssetAtPath<NativeAdPreviewSettings>(SettingsPath) == null)
                throw new IOException("Unity did not create the Native AdMob preview settings asset.");
        }

        static string[] Owners() => AssetDatabase.FindAssets("t:NativeAdPreviewSettings")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => !string.IsNullOrEmpty(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        static void RequireProjectAsset(string path) {
            if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) || Directory.Exists(path))
                throw new InvalidOperationException("Native AdMob preview settings must be a project-owned asset under Assets.");
        }

        static void EnsureFolder(string path) {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name) || !AssetDatabase.IsValidFolder(parent))
                throw new InvalidOperationException("Cannot create Native AdMob settings folder: " + path);
            AssetDatabase.CreateFolder(parent, name);
        }

        static void AddMetadata(List<FileChange> changes, string output) {
            var path = output;
            while (path.StartsWith("Assets/", StringComparison.Ordinal)) {
                var meta = path + ".meta";
                if (!File.Exists(meta) && !changes.Any(change => change.path == meta)) changes.Add(new FileChange(meta, "", "", "create"));
                path = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";
            }
        }

        static string State() {
            var owners = string.Join("\n", Owners().Select(path => path + ":" + Hash(path)));
            var google = Resources.Load<ScriptableObject>(GoogleSettingsResource);
            var googlePath = google == null ? "missing" : AssetDatabase.GetAssetPath(google);
            return owners + "\n" + googlePath + ":" + Hash(googlePath) + "\n" + EditorUserBuildSettings.activeBuildTarget;
        }

        static string Preparation(string state, IEnumerable<FileChange> changes) => HashText(state + "\n" + string.Join("\n", changes.Select(change => change.path + ":" + change.beforeHash + ":" + change.afterHash + ":" + change.operation)));

        static List<FileChange> Readback(IEnumerable<FileChange> changes) => changes.Select(change => new FileChange(change.path, change.beforeHash, Hash(change.path), change.operation)).ToList();

        static bool SameChanges(IReadOnlyList<FileChange> first, IReadOnlyList<FileChange> second) => first != null && second != null && first.Count == second.Count && first.Zip(second, (a, b) => a != null && b != null && a.path == b.path && a.beforeHash == b.beforeHash && a.afterHash == b.afterHash && a.operation == b.operation).All(value => value);
        static string Hash(string path) {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "";
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }
        static string HashText(string value) {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value ?? ""))).Replace("-", "").ToLowerInvariant();
        }
        static ActionResult Error(string code, string message) => new() { status = code, errorCode = code, message = message };
    }
}