using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using RiseOn.Serializables;
using RiseOn.Utils.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEngine;

namespace RiseOn.Ads.Editor {
    /// <summary>
    /// Project Settings > RiseOn > Ads: what blocks the build, then the settings asset as Odin draws it, the manager's section first.<br/>
    /// The settings asset's Inspector only opens this page.
    /// </summary>
    internal static class AdsSettingsProvider {
        internal const string PagePath = "Project/RiseOn/Ads";

        private static readonly SettingsTree tree = new();

        [MenuItem("RiseOn/Ads")]
        internal static void Open() {
            SettingsService.OpenProjectSettings(PagePath);
        }

        [SettingsProvider]
        private static SettingsProvider Create() {
            return new(PagePath, SettingsScope.Project) {
                guiHandler = _ => {
                    using var page = SettingsPage.Begin();
                    var settings = Find();
                    if (settings == null) {
                        EditorGUILayout.HelpBox("Create the Ads settings asset to configure advertising and startup.", MessageType.Info);
                        if (GUILayout.Button("Create Ads settings")) LoadOrCreate();
                        return;
                    }
                    if (GUILayout.Button("Configure startup")) SettingsService.OpenProjectSettings("Project/RiseOn/Bootstrapper");
                    Draw(settings);
                }
              , activateHandler   = (_, _) => {
                    AdNetworkCatalog.LoadAll();
                    MediationListDrawer.LoadVersions();
                }
              , deactivateHandler = tree.Dispose
              , keywords = new[] { "ads", "admob", "max", "levelplay", "banner", "interstitial", "rewarded", "app open" }
            };
        }

        /// <summary>The whole page for one settings asset.</summary>
        internal static void Draw(AdsSettings settings) {
            Adopt(settings);
            SettingsIssue.Draw(Issues(settings));
            var created = SessionState.GetString("RiseOn.Ads.CreatedManager", "");
            if (created.Length > 0) SettingsIssue.Draw(new[] { SettingsIssue.Info($"Created {created}. Update callers named by RISEONADS006 compiler errors to this manager; Create Own changes no caller or string.\n" + SessionState.GetString("RiseOn.Ads.ManagerCallers", ""), "Dismiss", () => SessionState.EraseString("RiseOn.Ads.CreatedManager")) });

            tree.Draw(settings);
        }

        /// <summary>Everything that would leave the game without ads, for the page and the build.</summary>
        internal static IEnumerable<SettingsIssue> Issues(AdsSettings settings) {
            if (SettingsAssetUtils.OutsideResources<AdsSettings>(AdsSettings.ResourceName) is { } path) {
                yield return new SettingsIssue(BuildTarget.NoTarget, true, $"{path} is outside a Resources folder, so the game cannot load it and shows no ad.", "Move to Ads Resources", () => {
                    const string Destination = "Assets/RiseOn/Ads/Resources/RiseOnAdsSettings.asset";
                    Directory.CreateDirectory(Path.GetDirectoryName(Destination));
                    AssetDatabase.Refresh();
                    var error = AssetDatabase.MoveAsset(path, Destination);
                    if (!string.IsNullOrEmpty(error)) Debug.LogError(error);
                });
            }

            if (!settings.HasValidEditorSortingOrder) {
                var field = nameof(AdsSettings.editorSortingOrder);
                yield return new SettingsIssue(BuildTarget.NoTarget, true, "Editor Sorting Order must be between 30000 and 32767. Choose an OS preview order on the Ads page.", "Edit sorting order", () => {
                    Open();
                    SettingsFocus.Request(settings, field);
                }, settings, field);
            }

            foreach (var issue in AdsSetupIssues.Collect(settings)) yield return issue;

            var candidates = Candidates();
            if (candidates.Count > 1) {
                yield return new SettingsIssue(BuildTarget.NoTarget, true, $"{string.Join(", ", candidates.Select(type => type.FullName))} all implement IAdsManager, so none runs; keep one.");
            } else if (candidates.Count == 0) {
                yield return SettingsIssue.Info("The project has no ads manager of its own, so the pack's DefaultAdsManager runs, with the Manager section's values. "
                                              + "Create Own, on the Manager bar, copies it into the game, with those values, for rules the game changes.");
            } else if (Problem(candidates[0]) is { } problem) {
                yield return new SettingsIssue(BuildTarget.NoTarget, true, problem + ".");
            } else if (settings.Manager?.GetType() != candidates[0]) {
                // Adopt waits while scripts fail to compile.
                yield return new SettingsIssue(BuildTarget.NoTarget, true, $"The settings hold no {candidates[0].Name} yet, so its fields cannot be edited.", "Take it", () => Adopt(settings));
            }

            // Both would start the same SDK, and every list naming the id would take both.
            var twice = settings.Mediations.GroupBy(mediation => mediation.Id).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
            if (twice.Count > 0) {
                yield return new SettingsIssue(BuildTarget.NoTarget, true, $"The mediations list {string.Join(", ", twice)} more than once; each SDK runs once.", "Remove extras", () => {
                    Undo.RecordObject(settings, "Remove extra ad mediations");
                    settings.RemoveExtraMediations();
                    EditorUtility.SetDirty(settings);
                });
            }

#if ADS_SUPPORT_REMOTECONFIG
            // The game would throw reading them at launch, and start no mediation.
            var lost = new List<AdFormat>();
            foreach (var (format, key) in settings.RemoteKeys) {
                if (key.Id != 0 && !AdRemoteKeys.Is(key.Id, typeof(string))) lost.Add(format);
            }

            if (lost.Count > 0) yield return new SettingsIssue(BuildTarget.NoTarget, true, $"Formats: the Remote Config keys of {string.Join(", ", lost)} are no longer string keys of Remote Config, which removed them or changed their type; pick others.");

            var lostSettings = RemoteKeyUses(settings).Where(use => use.KeyId != 0 && !AdRemoteKeys.Is(use.KeyId, use.Type)).Select(use => use.Setting).ToList();
            if (lostSettings.Count > 0) {
                yield return new SettingsIssue(BuildTarget.NoTarget, true, $"The Remote Config keys of {string.Join(", ", lostSettings)} are no longer keys of the setting's type in Remote Config, which removed them or changed their type; pick others.");
            }
#endif

            // Not blocking: a test build serves test ads on purpose.
            var tests = TestUnits(settings);
            if (tests.Count > 0) yield return new SettingsIssue(BuildTarget.NoTarget, false, $"Test is on for {string.Join(", ", tests)}: a build serves the network's test ads there and earns nothing; turn it off before a store build.");

            if (SerializationUtility.HasManagedReferencesWithMissingTypes(settings)) {
                yield return new SettingsIssue(BuildTarget.NoTarget, true, "A class the settings hold (a mediation, or a manager since replaced) was renamed or deleted.", "Clear it", () => SerializationUtility.ClearAllManagedReferencesWithMissingTypes(settings));
            }

            // Each ad unit id whose Test is on, as "admob Banner (Android)".
            static List<string> TestUnits(AdsSettings settings) {
                var found      = new List<string>();
                var mediations = settings.Mediations.ToList();
                var property   = new SerializedObject(settings).GetIterator();
                while (property.Next(true)) {
                    if (property.type != nameof(AdUnitId)) continue;

                    foreach (var (flag, platform) in new[] { (nameof(AdUnitId.androidTest), "Android"), (nameof(AdUnitId.iosTest), "iOS") }) {
                        if (property.FindPropertyRelative(flag) is { boolValue: true }) found.Add($"{Name(property.propertyPath, mediations)} ({platform})");
                    }
                }

                return found;

                // "mediations.Array.data[0].value.nativeInterstitial.UnitId" as "admob Native Interstitial Unit Id"; value is the SerRef's own field.
                static string Name(string path, List<IAdMediation> mediations) {
                    var match = Regex.Match(path, @"^mediations\.Array\.data\[(\d+)\]\.(?:value\.)?(.+)$");
                    if (!match.Success) return ObjectNames.NicifyVariableName(path);

                    var index = int.Parse(match.Groups[1].Value);
                    var owner = index < mediations.Count ? mediations[index].Id : "?";
                    return owner + " " + string.Join(" ", match.Groups[2].Value.Split('.').Select(ObjectNames.NicifyVariableName));
                }
            }

#if ADS_SUPPORT_REMOTECONFIG
            // Every AdRemoteSetting the asset holds, the manager's fields included, with its key and the type its value needs.
            static IEnumerable<(string Setting, int KeyId, Type Type)> RemoteKeyUses(AdsSettings settings) {
                var property = new SerializedObject(settings).GetIterator();
                while (property.Next(true)) {
                    if (!property.type.StartsWith("AdRemoteSetting") || property.FindPropertyRelative(nameof(AdRemoteSetting<object>.key) + "." + nameof(AdRemoteKey.id)) is not { } key || property.FindPropertyRelative(nameof(AdRemoteSetting<object>.value)) is not { } value) continue;

                    var type = value.propertyType switch {
                        SerializedPropertyType.Float   => typeof(float)
                      , SerializedPropertyType.Boolean => typeof(bool)
                      , SerializedPropertyType.Integer => typeof(int)
                      , SerializedPropertyType.String  => typeof(string)
                      , _                              => null
                    };
                    if (type != null) yield return (Nice(property.propertyPath), key.intValue, type);
                }

                // "manager.interstitialPacing.firstSeconds" as "Manager Interstitial Pacing First Seconds".
                static string Nice(string path) => string.Join(" ", path.Replace(".Array.data[", "[").Split('.').Select(ObjectNames.NicifyVariableName));
            }
#endif
        }



        /// <summary>Every class of the game's the pack could run, DefaultAdsManager aside; the source generator lets only one compile in an assembly.</summary>
        internal static List<Type> Candidates() {
            return TypeCache.GetTypesDerivedFrom<IAdsManager>().Where(type => type.IsClass && !type.IsAbstract && !type.IsGenericType && !type.IsNested && type.GetMethod("<Clone>$") == null && type != typeof(DefaultAdsManager)).ToList();
        }

        private static string Problem(Type type) {
            if (type.GetConstructor(Type.EmptyTypes) == null) return $"{type.Name} needs a constructor without parameters";
            if (!InBuilds(type)) return $"{type.Name} is in {type.Assembly.GetName().Name}, an Editor-only assembly: Play mode runs it, builds do not have it; move it to a runtime assembly";
            return null;
        }

        // TypeCache sees Editor assemblies too, and Play mode loads them, so only a build would miss the class.
        private static bool InBuilds(Type type) {
            playerAssemblies ??= new HashSet<string>(CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies).Select(assembly => assembly.name));
            return playerAssemblies.Contains(type.Assembly.GetName().Name);
        }

        // GetAssemblies takes some 150 ms and the page asks on every GUI event; a recompile reloads the domain, which
        // clears this with the assemblies it lists.
        private static HashSet<string> playerAssemblies;

        /// <summary>
        /// Makes the settings hold an instance of the game's one manager class, or DefaultAdsManager while there is none, keeping the fields when it already does; the game's class taking over from DefaultAdsManager takes the fields of the same names, as Create Own promises.<br/>
        /// And one of every mediation class in the project, so an adapter installed is on the page without a step of its own; a mediation no format lists serves nothing.<br/>
        /// Leaves them alone while scripts fail to compile, when a class could be missing only for now; a class gone is the page's to report.
        /// </summary>
        internal static void Adopt(AdsSettings settings) {
            if (EditorUtility.scriptCompilationFailed) return;

            var held    = settings.EditableMediations.Where(entry => entry.Value != null).Select(entry => entry.Value.GetType()).ToHashSet();
            var missing = TypeCache.GetTypesDerivedFrom<IAdMediation>().Where(type => !type.IsAbstract && !type.IsGenericType && !held.Contains(type) && type.GetConstructor(Type.EmptyTypes) != null && InBuilds(type) && !Leaving(type)).ToList();
            foreach (var type in missing) settings.EditableMediations.Add(new SerRef<IAdMediation>((IAdMediation) Activator.CreateInstance(type)));
            if (missing.Count > 0) EditorUtility.SetDirty(settings);

            var candidates = Candidates();
            var runs       = candidates.Count == 0 ? typeof(DefaultAdsManager) : candidates.Count == 1 && Problem(candidates[0]) == null ? candidates[0] : null;
            if (runs != null && settings.Manager?.GetType() != runs) {
                var manager = Activator.CreateInstance(runs);
                if (settings.Manager is DefaultAdsManager taken) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(taken), manager);

                var asset = new SerializedObject(settings);
                asset.FindProperty(nameof(AdsSettings.manager)).managedReferenceValue = manager;
                asset.ApplyModifiedPropertiesWithoutUndo();
            }

            DeferredSave.Request(settings);

            // An adapter being uninstalled keeps its class until the domain reloads; taking it back would save it into the settings with no class.
            static bool Leaving(Type type) {
                return UnityEditor.PackageManager.PackageInfo.FindForAssembly(type.Assembly) is { } package && PackageJobs.Removes(package.name);
            }
        }

        internal static AdsSettings Find() => SettingsAssetUtils.Find<AdsSettings>(AdsSettings.ResourceName);

        internal static AdsSettings LoadOrCreate() {
            var existing = Find();
            if (existing != null) return existing;
            const string Path = "Assets/RiseOn/Ads/Resources/RiseOnAdsSettings.asset";
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            AssetDatabase.Refresh();
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            AssetDatabase.CreateAsset(settings, Path);
            return settings;
        }

        // DefaultAdsManager.cs as the game's own class: its name, in the project's root namespace or none, a header saying whose it is.
        // The developer updates callers; the settings' values follow in Adopt once it compiles.
        // Writes nothing when the pack's file is not as expected, or when the copy would miss the build or clash with a type of its name: see Unreachable.
        internal static void CreateOwnManager() {
            var path = EditorUtility.SaveFilePanelInProject("Own ads manager", "AdsManager", "cs", "A copy of the pack's DefaultAdsManager, the class taking the file's name; the Manager section's values go with it. Update callers separately.");
            if (!string.IsNullOrEmpty(path)) CreateOwnManager(path);
        }

        internal static void CreateOwnManager(string path) {
            var name = Path.GetFileNameWithoutExtension(path);
            if (!IsIdentifier(name)) {
                Debug.LogError($"{nameof(AdsSettingsProvider)}: {name} cannot be a class name");
                return;
            }

            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(DefaultAdsManager).Assembly);
            var source  = package == null ? null : Path.Combine(package.resolvedPath, "Runtime", nameof(DefaultAdsManager) + ".cs");
            if (source == null || !File.Exists(source)) {
                Debug.LogError($"{nameof(AdsSettingsProvider)}: the pack's {nameof(DefaultAdsManager)}.cs is not where the pack keeps it, so there is nothing to copy");
                return;
            }

            var space = EditorSettings.projectGenerationRootNamespace;
            if (!string.IsNullOrEmpty(space) && space.Split('.').Any(part => !IsIdentifier(part))) {
                Debug.LogError($"{nameof(AdsSettingsProvider)}: {space} cannot be a namespace");
                return;
            }

            var own   = OwnManagerSource(File.ReadAllText(source), name, space);
            if (own == null) {
                Debug.LogError($"{nameof(AdsSettingsProvider)}: the pack's {nameof(DefaultAdsManager)}.cs is not in the shape Create Own copies, so it wrote nothing");
                return;
            }

            // The copy retains the manager's members and serialized field keys.
            if (Unreachable(path, name) is { } reason) {
                Debug.LogError($"Ads: Create Own wrote nothing: {reason}");
                return;
            }

            File.WriteAllBytes(path, new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(own.TrimEnd('\r', '\n'))).ToArray());
            SessionState.SetString("RiseOn.Ads.CreatedManager", name);
            SessionState.EraseString("RiseOn.Ads.ManagerCallers");
            AssetDatabase.Refresh();
            Debug.Log($"Ads: created {path}. Update references to DefaultAdsManager in the project's scripts to {name}; Create Own changes no caller.");

            // Why the copy at path would miss the build, or clash with a type of its name; null when nothing stands in the way.
            // The compiler reports a missing reference in the copy's assembly.
            static string Unreachable(string path, string name) {
                var player = CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies).Select(assembly => assembly.name).ToHashSet();
                var target = Path.GetFileNameWithoutExtension(CompilationPipeline.GetAssemblyNameFromScriptPath(path));
                if (target == null || !player.Contains(target)) {
                    return $"{path} would compile in {target ?? "no assembly"}, which the build leaves out, such as an Editor folder's; save it where the game's runtime scripts are.";
                }

                // A visible type of the same name would clash with the generated class.
                var all      = CompilationPipeline.GetAssemblies().ToDictionary(assembly => assembly.name);
                var visible  = new[] { target }.Where(origin => origin != null && all.ContainsKey(origin)).SelectMany(origin => References(all[origin]).Append(origin)).ToHashSet();
                var taken    = AppDomain.CurrentDomain.GetAssemblies().Where(assembly => visible.Contains(assembly.GetName().Name)).SelectMany(Types)
                                        .Where(type => type.Name == name && !type.IsNested && (type.IsPublic || all.ContainsKey(type.Assembly.GetName().Name)))
                                        .Select(type => type.FullName).Distinct().ToList();
                if (taken.Count > 0) return $"the project already has a type named {name} ({string.Join(", ", taken)}); save the file under another name.";

                return null;

                static HashSet<string> References(UnityEditor.Compilation.Assembly assembly) {
                    return assembly.allReferences.Select(Path.GetFileNameWithoutExtension).ToHashSet();
                }

                static IEnumerable<Type> Types(System.Reflection.Assembly assembly) {
                    try {
                        return assembly.GetTypes();
                    } catch (System.Reflection.ReflectionTypeLoadException e) {
                        return e.Types.Where(type => type != null);
                    }
                }
            }
        }

        // Contextual keywords are also excluded so the declaration is unambiguous in every supported compiler.
        internal static bool IsIdentifier(string name) {
            const string Keywords = " __arglist __makeref __reftype __refvalue abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while add alias and ascending async await by descending dynamic equals file from get global group init into join let managed nameof nint not notnull nuint on or orderby partial record remove required scoped select set unmanaged value var when where with yield ";
            return name != null && Regex.IsMatch(name, @"^[_\p{L}\p{Nl}][_\p{L}\p{Nl}\p{Nd}\p{Pc}\p{Mn}\p{Mc}]*$") && !Keywords.Contains(" " + name + " ");
        }

        private const string PackNamespace = "namespace RiseOn.Ads {";
        private const string PackHeader    = "/// The pack runs it while the project has no ads manager of its own; Create Own, beside its script on that page, copies it into the game, values and all, to change.";

        /// <summary>The game's copy of DefaultAdsManager's source, or null when the source lacks what the copy rewrites.</summary>
        internal static string OwnManagerSource(string source, string name, string space) {
            if (!IsIdentifier(name) || !string.IsNullOrEmpty(space) && space.Split('.').Any(part => !IsIdentifier(part))) return null;

            var lines = source.Replace("\r\n", "\n").Split('\n').ToList();
            var open  = lines.FindIndex(line => line == PackNamespace);
            var close = lines.FindLastIndex(line => line == "}");
            var usings = lines.FindLastIndex(line => line.StartsWith("using "));
            if (open < 0 || close <= open || usings < 0 || usings > open || !source.Contains(PackHeader)) return null;

            var header = $"/// The game's own, copied from the pack's DefaultAdsManager: change what the game needs. The pack seals it and compiles {name}.Ins, the running instance, into it.";
            for (var i = open + 1; i < close; i++) lines[i] = lines[i].Replace(nameof(DefaultAdsManager), name).Replace(PackHeader, header);
            if (string.IsNullOrEmpty(space)) {
                lines.RemoveAt(close);
                for (var i = open + 1; i < close; i++) lines[i] = lines[i].StartsWith("    ") ? lines[i].Substring(4) : lines[i];
                lines.RemoveAt(open);
            } else {
                lines[open] = $"namespace {space} {{";
            }

            // In the usings' order, System's first: before the first other one that sorts after it.
            var at = lines.FindIndex(line => line.StartsWith("using ") && !line.StartsWith("using System") && string.CompareOrdinal(line, "using RiseOn.Ads;") > 0);
            lines.Insert(at < 0 || at > usings ? usings + 1 : at, "using RiseOn.Ads;");
            return string.Join("\r\n", lines);
        }

        // After every script reload: a manager class was written, renamed or replaced.
        [InitializeOnLoadMethod]
        private static void AdoptAfterReload() {
            CompilationPipeline.assemblyCompilationFinished += RecordCallers;
            EditorApplication.delayCall += () => {
                var settings = Find();
                if (settings) Adopt(settings);
            };

            static void RecordCallers(string assembly, CompilerMessage[] messages) {
                if (SessionState.GetString("RiseOn.Ads.CreatedManager", "").Length == 0) return;
                var previous = SessionState.GetString("RiseOn.Ads.ManagerCallers", "").Split('\n').Where(line => line.Length > 0);
                var current = messages.Where(message => message.message.Contains("RISEONADS006")).Select(message => $"{message.file}:{message.line}");
                SessionState.SetString("RiseOn.Ads.ManagerCallers", string.Join("\n", previous.Union(current)));
            }
        }
    }

    [CustomEditor(typeof(AdsSettings))]
    internal sealed class AdsSettingsInspector : SettingsAssetInspector {
        protected override string PagePath => AdsSettingsProvider.PagePath;
    }

    /// <summary>Stops a build that would show no ad, and warns of what the page warns of, such as test units left on.</summary>
    internal sealed class AdsBuildCheck : IPreprocessBuildWithReport {
        public int callbackOrder => int.MinValue;

        public void OnPreprocessBuild(BuildReport report) {
            Check(AdsSettingsProvider.Find(), report.summary.platform);
        }

        internal static void Check(AdsSettings settings, BuildTarget target) {
            if (target is not BuildTarget.Android and not BuildTarget.iOS) return;
            if (settings) AdsSettingsProvider.Adopt(settings);
            var issues   = (settings ? AdsSettingsProvider.Issues(settings) : AdsSetupIssues.Collect(null)).Where(issue => issue.Concerns(target)).ToList();
            var blocking = issues.Where(issue => issue.Blocking).Select(issue => issue.Message).ToList();
            if (blocking.Count > 0) throw new BuildFailedException("Ads: fix these before building, Project Settings > RiseOn > Ads has a button for some:\n- " + string.Join("\n- ", blocking));

            foreach (var issue in issues.Where(issue => !issue.IsInfo)) Debug.LogWarning("Ads: " + issue.Message);
        }
    }
}