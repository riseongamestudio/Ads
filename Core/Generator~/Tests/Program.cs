// Offline regression: real Ads + Unity metadata, no provider or Unity process.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal static class Program {
    private const string Started = "void global::RiseOn.Ads.IAdsManager.Started() {}";
    private static readonly CSharpParseOptions Parse = new CSharpParseOptions(LanguageVersion.CSharp9);
    private sealed class Case {
        public string Name;
        public string[] Sources;
        public string Diagnostic;
        public int Count;
        public bool Collision => Diagnostic == "RISEONADS008";
        public Case(string name, string[] sources, string diagnostic = null, int count = 1) {
            Name = name; Sources = sources; Diagnostic = diagnostic; Count = count;
        }
    }
    private sealed class Observation {
        public bool InputCompiles { get; set; }
        public bool OutputCompiles { get; set; }
        public string[] InputErrors { get; set; }
        public string[] OutputErrors { get; set; }
        public string[] Diagnostics { get; set; }
        public string[] Generated { get; set; }
    }
    private static string Manager(string name = "Manager", string members = "", string prefix = "public partial", string ns = null) {
        var code = prefix+" class "+name+" : global::RiseOn.Ads.IAdsManager { "+Started+" "+members+" }";
        return ns == null ? code : "namespace "+ns+" { "+code+" }";
    }
    private static void Require(bool value, string message) {
        if (!value) throw new Exception(message);
    }
    private static string[] Errors(IEnumerable<Diagnostic> ds) {
        return ds.Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.Id+": "+d.GetMessage()).ToArray();
    }
    private static Observation Observe(ISourceGenerator generator, Case item, MetadataReference[] refs, string save) {
        var trees = item.Sources.Select((s,i) => CSharpSyntaxTree.ParseText(s, Parse, i == 0 ? "Manager.cs" : "OtherPart.g.cs")).ToArray();
        var input = CSharpCompilation.Create("AdsConsumer", trees, refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var inputBytes = new MemoryStream();
        var inputEmit = input.Emit(inputBytes);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new[] {generator}, parseOptions: Parse);
        driver = driver.RunGeneratorsAndUpdateCompilation(input, out var output, out var diagnostics);
        var result = driver.GetRunResult();
        Require(result.Results.All(r => r.Exception == null), item.Name+": generator exception");
        using var bytes = new MemoryStream();
        var emit = output.Emit(bytes);
        var generated = result.Results.SelectMany(r => r.GeneratedSources).ToArray();
        if (save != null) {
            Directory.CreateDirectory(save);
            for (int i=0; i<item.Sources.Length; i++) File.WriteAllText(Path.Combine(save, i == 0 ? "Manager.cs" : "OtherPart.g.cs"), item.Sources[i]);
            foreach (var source in generated) File.WriteAllText(Path.Combine(save, source.HintName), source.SourceText.ToString());
        }
        return new Observation {
            InputCompiles = inputEmit.Success, OutputCompiles = emit.Success,
            InputErrors = Errors(inputEmit.Diagnostics), OutputErrors = Errors(emit.Diagnostics),
            Diagnostics = diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(d => d.Id+"|"+d.GetMessage()+"|"+Path.GetFileName(d.Location.GetLineSpan().Path)+"|"+d.Location.GetLineSpan().StartLinePosition).ToArray(),
            Generated = generated.Select(g => g.SourceText.ToString()).ToArray()
        };
    }
    private static ISourceGenerator FromDll(string path) {
        var assembly = Assembly.Load(File.ReadAllBytes(path));
        return (ISourceGenerator)Activator.CreateInstance(assembly.GetTypes().Single(t => typeof(ISourceGenerator).IsAssignableFrom(t)));
    }
    private static ISourceGenerator FromSource(string path, string name) {
        var tpa = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator);
        var refs = tpa.Concat(new[] { typeof(Compilation).Assembly.Location, typeof(CSharpCompilation).Assembly.Location })
            .Distinct().Select(p => MetadataReference.CreateFromFile(p));
        var build = CSharpCompilation.Create(name, new[] { CSharpSyntaxTree.ParseText(File.ReadAllText(path), Parse) },
            refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var image = new MemoryStream();
        var emitted = build.Emit(image);
        Require(emitted.Success, "Source generator compilation: "+string.Join("; ", Errors(emitted.Diagnostics)));
        var assembly = Assembly.Load(image.ToArray());
        return (ISourceGenerator)Activator.CreateInstance(assembly.GetTypes().Single(t => typeof(ISourceGenerator).IsAssignableFrom(t)));
    }
    private static string Canonical(Observation value) => JsonSerializer.Serialize(value);
    private static void Run(string[] args) {
        // references.json original-source original-dll patched-source patched-dll candidate-dll artifacts report
        var refs = JsonSerializer.Deserialize<string[]>(File.ReadAllText(args[0])).Select(p => MetadataReference.CreateFromFile(p)).ToArray();
        var generators = new Dictionary<string, ISourceGenerator> {
            ["baseline-source"] = FromSource(args[1], "BaselineAdsSource"),
            ["baseline-dll"] = FromDll(args[2]),
            ["patched-source"] = FromSource(args[3], "PatchedAdsSource"),
            ["patched-dll"] = FromDll(args[4]),
            ["candidate-dll"] = FromDll(args[5])
        };
        var cases = new List<Case>();
        void Add(string name, string source, string diagnostic = null, int count = 1) => cases.Add(new Case(name, new[] {source}, diagnostic, count));
        foreach (var name in new[] {"OrdinaryManager", "@record", "@var", "@class", "@__arglist", "@__makeref", "@__reftype", "@__refvalue", "ins", "registerWithRiseOnAds"})
            Add("control-type-"+name.TrimStart('@'), Manager(name));
        Add("control-keyword-namespace", Manager("@class", ns: "@event.@namespace"));
        Add("control-serializable", "[global::System.Serializable] "+Manager());
        Add("control-unrelated-types", Manager()+" public class Ins {} public class RegisterWithRiseOnAds {}");
        Add("control-unrelated-members", Manager()+" public class Other { public int Ins; public void RegisterWithRiseOnAds() {} }");
        Add("control-case-sensitive-members", Manager(members: "private int ins; private void registerWithRiseOnAds() {}"));
        Add("control-suffix-members", Manager(members: "private int Ins2; private void RegisterWithRiseOnAds2() {}"));
        Add("control-registration-overload", Manager(members: "public void RegisterWithRiseOnAds(int value) {}"));
        Add("control-registration-generic", Manager(members: "public void RegisterWithRiseOnAds<T>() {}"));
        Add("control-registration-optional", Manager(members: "public void RegisterWithRiseOnAds(int value = 0) {}"));
        Add("control-registration-params", Manager(members: "public void RegisterWithRiseOnAds(params int[] values) {}"));
        Add("control-explicit-interface", "public interface Other { int Ins { get; } void RegisterWithRiseOnAds(); } "+
            "public partial class Manager : global::RiseOn.Ads.IAdsManager, Other { "+Started+" int Other.Ins => 1; void Other.RegisterWithRiseOnAds() {} }");
        Add("control-inherited-members", "public class Parent { public static int Ins; public static void RegisterWithRiseOnAds() {} } "+
            "public partial class Manager : Parent, global::RiseOn.Ads.IAdsManager { "+Started+" }");
        cases.Add(new Case("control-other-partial", new[] {Manager(), "public partial class Manager { public int Value; }"}));
        foreach (var name in new[] {"Ins", "RegisterWithRiseOnAds", "\\u0049ns", "@Ins", "@RegisterWithRiseOnAds"})
            Add("collision-type-"+name.Replace("\\", "unicode-"), Manager(name), "RISEONADS008");
        var members = new Dictionary<string,string> {
            ["Ins-field"] = "private int Ins;",
            ["Ins-property"] = "public static Manager Ins => null;",
            ["Ins-method"] = "public void Ins() {}",
            ["Ins-event"] = "public event global::System.Action Ins;",
            ["Ins-type"] = "public class Ins {}",
            ["Ins-escaped"] = "private int @Ins;",
            ["Ins-unicode"] = "private int \\u0049ns;",
            ["Register-method"] = "private static void RegisterWithRiseOnAds() {}",
            ["Register-instance"] = "public void RegisterWithRiseOnAds() {}",
            ["Register-field"] = "public int RegisterWithRiseOnAds;",
            ["Register-property"] = "public int RegisterWithRiseOnAds => 1;",
            ["Register-event"] = "public event global::System.Action RegisterWithRiseOnAds;",
            ["Register-type"] = "public class RegisterWithRiseOnAds {}",
            ["Register-escaped"] = "private int @RegisterWithRiseOnAds;"
        };
        foreach (var pair in members) Add("collision-member-"+pair.Key, Manager(members: pair.Value), "RISEONADS008");
        cases.Add(new Case("collision-other-partial", new[] {Manager(), "public partial class Manager { private int Ins; }"}, "RISEONADS008"));
        Add("collision-both-reversed", Manager(members: "private int RegisterWithRiseOnAds; private int Ins;"), "RISEONADS008", 2);
        // Real previous generator output supplied as an existing generated source tree.
        var oldOutput = Observe(generators["baseline-dll"], new Case("old-output", new[] {Manager()}), refs, null);
        Require(oldOutput.OutputCompiles && oldOutput.Generated.Length == 1, "Original manager output");
        cases.Add(new Case("collision-existing-generated-output", new[] {Manager(), oldOutput.Generated[0]}, "RISEONADS008", 2));
        cases.Add(new Case("collision-generated-register", new[] {Manager(), "// <auto-generated/>\npublic partial class Manager { private static void RegisterWithRiseOnAds() {} }"}, "RISEONADS008"));
        Add("regression-not-partial", Manager(prefix: "public"), "RISEONADS001");
        Add("regression-generic", Manager("Manager<T>"), "RISEONADS001");
        Add("regression-nested", "public class Outer { "+Manager()+" }", "RISEONADS001");
        Add("regression-abstract", Manager(prefix: "public abstract partial"), "RISEONADS005");
        Add("regression-constructor", Manager(members: "private Manager() {}"), "RISEONADS007");
        Add("regression-interface", "public interface Other : global::RiseOn.Ads.IAdsManager {}", "RISEONADS004");
        Add("regression-two-managers", Manager("First")+Manager("Second"), "RISEONADS003", 2);
        Add("regression-default-used", Manager(members: "public static object Fallback => global::RiseOn.Ads.DefaultAdsManager.Ins;"), "RISEONADS006");
        var rows = new List<object>();
        foreach (var item in cases) {
            var results = new Dictionary<string, Observation>();
            foreach (var pair in generators) {
                var save = pair.Key == "baseline-dll" || pair.Key == "patched-dll" ? Path.Combine(args[6], pair.Key, item.Name) : null;
                var value = Observe(pair.Value, item, refs, save);
                Require(value.InputCompiles, item.Name+": invalid fixture: "+string.Join("; ", value.InputErrors));
                // Same compilation twice must produce the exact ordered diagnostics and output.
                Require(Canonical(value) == Canonical(Observe(pair.Value, item, refs, null)), item.Name+": nondeterministic "+pair.Key);
                if (pair.Key.StartsWith("baseline")) {
                    if (item.Diagnostic == null) Require(value.OutputCompiles && value.Diagnostics.Length == 0, item.Name+": original control");
                    if (item.Collision) Require(!value.OutputCompiles && value.Generated.Length == 1 && value.Diagnostics.Length == 0, item.Name+": not an actual baseline collision");
                } else if (item.Diagnostic == null) {
                    Require(value.OutputCompiles && value.Diagnostics.Length == 0 && value.Generated.Length == 1, item.Name+": valid control rejected");
                } else {
                    Require(value.Diagnostics.Length == item.Count && value.Diagnostics.All(d => d.StartsWith(item.Diagnostic+"|")), item.Name+": expected "+item.Diagnostic+", got "+string.Join("; ", value.Diagnostics));
                    Require(value.OutputCompiles, item.Name+": generated compiler cascade: "+string.Join("; ", value.OutputErrors));
                    if (item.Diagnostic != "RISEONADS006") Require(value.Generated.Length == 0, item.Name+": invalid input emitted");
                    if (item.Count == 2 && item.Collision) Require(value.Diagnostics[0].Contains("'Ins'") && value.Diagnostics[1].Contains("'RegisterWithRiseOnAds'"), item.Name+": diagnostic order");
                }
                results[pair.Key] = value;
            }
            Require(Canonical(results["baseline-source"]) == Canonical(results["baseline-dll"]), item.Name+": baseline source/DLL mismatch");
            Require(Canonical(results["patched-source"]) == Canonical(results["patched-dll"]), item.Name+": patched source/DLL mismatch");
            Require(Canonical(results["patched-source"]) == Canonical(results["candidate-dll"]), item.Name+": candidate source/DLL mismatch");
            if (item.Diagnostic == null) Require(Canonical(results["baseline-dll"]) == Canonical(results["patched-dll"]), item.Name+": changed valid output");
            if (item.Diagnostic != null && !item.Collision) Require(Canonical(results["baseline-dll"]) == Canonical(results["patched-dll"]), item.Name+": changed previous diagnostic");
            if (item.Name == "collision-type-Ins" || item.Name == "collision-type-RegisterWithRiseOnAds")
                Require(results["baseline-dll"].OutputErrors.Any(e => e.StartsWith("CS0542:")), item.Name+": failed to reproduce SWEEP");
            rows.Add(new {name = item.Name, expectedDiagnostic = item.Diagnostic, expectedCount = item.Diagnostic == null ? 0 : item.Count,
                collision = item.Collision, repeatDeterministic = true, sourceDllAligned = true, results});
        }
        var report = new {passed = true, caseCount = cases.Count, observationCount = cases.Count*generators.Count*2,
            controlCount = cases.Count(c => c.Diagnostic == null), collisionCount = cases.Count(c => c.Collision),
            previousDiagnosticCount = cases.Count(c => c.Diagnostic != null && !c.Collision),
            realReferences = true, noUnityOrProvidersLaunched = true, roslyn = typeof(Compilation).Assembly.FullName, rows};
        File.WriteAllText(args[7], JsonSerializer.Serialize(report, new JsonSerializerOptions {WriteIndented = true}));
        Console.WriteLine("PASS "+cases.Count+" cases; "+cases.Count*generators.Count*2+" paired/repeat observations; source/DLL aligned.");
    }
    public static int Main(string[] args) {
        try { Run(args); return 0; }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}