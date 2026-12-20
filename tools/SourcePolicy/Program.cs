using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class SourcePolicy {
    private static readonly string[] packages = { "Core", "AdMob", "AdMob.Native", "Max", "LevelPlay" };
    private static readonly Regex greyWord = new Regex(@"\bgrey\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static int Main(string[] args) {
        try {
            if (args.Length == 1 && args[0] is "--self-test") return RunFixtures();
            if (args.Length != 3 || (args[1] != "--ref" && args[1] != "--worktree")) {
                Console.Error.WriteLine("Usage: SourcePolicy <repo> --ref <revision> | <repo> --worktree - | --self-test");
                return 2;
            }
            var root = Path.GetFullPath(args[0]);
            var revision = args[2];
            var worktree = args[1] is "--worktree";
            var paths = worktree
                    ? Git(root, "ls-files", "--cached", "--others", "--exclude-standard", "-z", "--", packages).Split('\0', StringSplitOptions.RemoveEmptyEntries)
                    : Git(root, "ls-tree", "-r", "--name-only", "-z", revision, "--", packages).Split('\0', StringSplitOptions.RemoveEmptyEntries);
            var sources = paths.Where(path => path.EndsWith(".cs", StringComparison.Ordinal))
                    .ToDictionary(path => path, path => worktree ? File.ReadAllText(Path.Combine(root, path)) : Git(root, "show", revision + ":" + path));
            if (sources.Count == 0) throw new InvalidOperationException("No package C# sources in the selected snapshot.");
            var errors = Inspect(sources);
            const string NativeEditor = "AdMob.Native/Editor/RiseOn.Ads.AdMob.Native.Editor.asmdef";
            var editor = worktree ? File.ReadAllText(Path.Combine(root, NativeEditor)) : Git(root, "show", revision + ":" + NativeEditor);
            if (!ReferencesNativeRuntime(editor)) errors.Add(NativeEditor + ": Native preview settings require the native runtime assembly.");
            foreach (var error in errors) Console.Error.WriteLine(error);
            Console.WriteLine($"SOURCE_POLICY files={sources.Count} errors={errors.Count} snapshot={(worktree ? "worktree" : revision)}");
            return errors.Count == 0 ? 0 : 1;
        } catch (Exception error) {
            Console.Error.WriteLine(error);
            return 2;
        }

        static string Git(string root, params object[] arguments) {
            var info = new ProcessStartInfo("git") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8 };
            foreach (var argument in arguments) {
                if (argument is string[] many) foreach (var value in many) info.ArgumentList.Add(value);
                else info.ArgumentList.Add((string)argument);
            }
            using var process = Process.Start(info);
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(30000)) {
                process.Kill(true);
                throw new TimeoutException("Git exceeded 30 seconds.");
            }
            if (process.ExitCode != 0) throw new InvalidOperationException(error.GetAwaiter().GetResult());
            return output.GetAwaiter().GetResult();
        }

        static bool ReferencesNativeRuntime(string json) {
            using var assembly = JsonDocument.Parse(json);
            return assembly.RootElement.GetProperty("references").EnumerateArray()
                .Any(reference => reference.GetString() == "RiseOn.Ads.AdMob.Native");
        }

        static int RunFixtures() {
            const string Preview = "AdMob.Native/Runtime/Platforms/Editor/Preview/";
            var cases = new[] {
                ("multiple and multiline const", "class C { void M() { const /* gap */ int lower = 1, other = 2; const\n int third = 3; } }", 3),
                ("escaped and Unicode names", @"class C { void M() { const int @lower = 1, \u006cod = 2, \u03a9Size = 3; } }", 2),
                ("upper snake", "class C { const int UPPER_SNAKE = 2; }", 1),
                ("ignore strings comments and ordinary locals", @"class C { void M() { var size = 3; const string Text = ""const int lower = 1; Grey""; /* const int lower = 1; */ } }", 0),
                ("inactive and nested branches", "#if UNITY_EDITOR\nclass C { void M() { const int lower = 1; } }\n#if FEATURE\nclass D { const int second = 2; }\n#endif\n#endif", 2),
                ("source declaration", "partial class C { public int Grey; }", 1),
                ("comment prose", "// grey\nclass C { /* Grey */ }", 2),
                ("XML prose", "/// <summary>The grey surface.</summary>\nclass C {}", 1),
                ("preserve rich text and external API", @"class C { string Text = ""<color=grey>Grey</color>""; object M() { return UnityEngine.Color.grey; } }", 0)
            };
            foreach (var (name, source, expected) in cases) {
                var syntaxErrors = CSharpSyntaxTree.ParseText(source).GetDiagnostics().Where(error => error.Severity is DiagnosticSeverity.Error);
                if (syntaxErrors.Any()) throw new InvalidOperationException(name + ": invalid fixture syntax");
                var errors = Inspect(new Dictionary<string, string> { [Preview + "Fixture.cs"] = source });
                if (errors.Count != expected) throw new InvalidOperationException($"{name}: expected {expected}, got {string.Join("; ", errors)}");
                Console.WriteLine("PASS " + name);
            }
            var partials = new Dictionary<string, string> {
                [Preview + "Palette.cs"] = "partial class C { class Palette { public int Grey; } Palette Theme; }",
                [Preview + "Card.cs"] = "partial class C { int M() { return Theme.Grey; } }"
            };
            if (Inspect(partials).Count != 2) throw new InvalidOperationException("Partial source symbol was not resolved.");
            partials[Preview + "Palette.cs"] = partials[Preview + "Palette.cs"].Replace("Grey", "Gray");
            partials[Preview + "Card.cs"] = partials[Preview + "Card.cs"].Replace("Grey", "Gray");
            if (Inspect(partials).Count != 0) throw new InvalidOperationException("Corrected partials failed.");
            Console.WriteLine("PASS partial symbol and corrected control");
            using var image = new MemoryStream();
            var vendor = CSharpCompilation.Create("Vendor", new[] { CSharpSyntaxTree.ParseText("namespace UnityEngine { public struct Color { public static int grey; } }") },
                    new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) }, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            if (!vendor.Emit(image).Success) throw new InvalidOperationException("Cannot build external API fixture.");
            var api = new Dictionary<string, string> { [Preview + "External.cs"] = "class C { int M() { return UnityEngine.Color.grey; } }" };
            if (Inspect(api, MetadataReference.CreateFromImage(image.ToArray())).Count != 0) throw new InvalidOperationException("External API spelling was rejected.");
            Console.WriteLine("PASS resolved external API symbol");
            if (ReferencesNativeRuntime(@"{""references"":[""RiseOn.Core.Editor""]}") ||
                !ReferencesNativeRuntime(@"{""references"":[""RiseOn.Ads.AdMob.Native"",""RiseOn.Core.Editor""]}"))
                throw new InvalidOperationException("Native preview runtime reference check failed.");
            Console.WriteLine("PASS Native AdMob preview assembly dependency");
            Console.WriteLine($"FIXTURES_PASS count={cases.Length + 3}");
            return 0;
        }
    }

    private static List<string> Inspect(Dictionary<string, string> sources, MetadataReference external = null) {
        var parse = new CSharpParseOptions(LanguageVersion.Latest, documentationMode: DocumentationMode.Parse);
        var trees = sources.Select(pair => CSharpSyntaxTree.ParseText(pair.Value, parse, pair.Key)).ToArray();
        var references = new List<MetadataReference> { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) };
        if (external != null) references.Add(external);
        var compilation = CSharpCompilation.Create("Policy", trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var errors = new HashSet<string>();
        foreach (var tree in trees) Scan(tree, compilation.GetSemanticModel(tree), 0, tree, parse, errors);
        return errors.OrderBy(value => value, StringComparer.Ordinal).ToList();

        static void Scan(SyntaxTree tree, SemanticModel model, int offset, SyntaxTree original, CSharpParseOptions parse, HashSet<string> errors) {
            var root = tree.GetRoot();
            var preview = tree.FilePath.StartsWith("AdMob.Native/Runtime/Platforms/Editor/Preview/", StringComparison.Ordinal);
            foreach (var declaration in root.DescendantNodes().OfType<VariableDeclarationSyntax>()) {
                var modifiers = declaration.Parent is LocalDeclarationStatementSyntax local ? local.Modifiers
                        : declaration.Parent is FieldDeclarationSyntax field ? field.Modifiers : default;
                if (!modifiers.Any(SyntaxKind.ConstKeyword)) continue;
                foreach (var variable in declaration.Variables) {
                    var name = variable.Identifier.ValueText;
                    if (name.Length == 0 || !char.IsUpper(name, 0) || name.Contains('_')) Report(variable.Identifier.SpanStart, "CONST_CASE", name, offset, original, errors);
                }
            }
            if (preview) {
                foreach (var token in root.DescendantTokens()) {
                    if (!token.IsKind(SyntaxKind.IdentifierToken) || !greyWord.IsMatch(token.ValueText)) continue;
                    // A declaration is owned here even when Unity types are unresolved.
                    var symbol = model.GetDeclaredSymbol(token.Parent) ?? model.GetSymbolInfo(token.Parent).Symbol;
                    if (symbol != null && symbol.Locations.Any(location => location.IsInSource)) Report(token.SpanStart, "OWNED_SPELLING", token.ValueText, offset, original, errors);
                }
                foreach (var trivia in root.DescendantTrivia()) {
                    if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)) {
                        foreach (Match match in greyWord.Matches(trivia.ToString())) Report(trivia.SpanStart + match.Index, "COMMENT_SPELLING", match.Value, offset, original, errors);
                    }
                }
                foreach (var xml in root.DescendantNodes(descendIntoTrivia: true).OfType<XmlTextSyntax>()) {
                    foreach (Match match in greyWord.Matches(xml.ToString())) Report(xml.SpanStart + match.Index, "COMMENT_SPELLING", match.Value, offset, original, errors);
                }
            }
            // Roslyn exposes inactive branches as trivia. Parse those too, including nested branches.
            foreach (var trivia in root.DescendantTrivia().Where(value => value.IsKind(SyntaxKind.DisabledTextTrivia))) {
                var inactive = CSharpSyntaxTree.ParseText(trivia.ToFullString(), parse.WithKind(SourceCodeKind.Script), tree.FilePath);
                var inactiveCompilation = CSharpCompilation.CreateScriptCompilation("Inactive", inactive,
                        new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) });
                Scan(inactive, inactiveCompilation.GetSemanticModel(inactive), offset + trivia.SpanStart, original, parse, errors);
            }

            static void Report(int position, string rule, string name, int offset, SyntaxTree original, HashSet<string> errors) {
                var line = original.GetLineSpan(new Microsoft.CodeAnalysis.Text.TextSpan(offset + position, 0)).StartLinePosition;
                errors.Add($"{original.FilePath}:{line.Line + 1}:{line.Character + 1}: {rule}: {name}");
            }
        }
    }
}