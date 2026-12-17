using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace RiseOn.Ads.Generator {
    /// <summary>
    /// Compiles into the game's assembly, for the one class implementing IAdsManager, <c>sealed</c>, an <c>Ins</c> and the registration the pack starts it from.<br/>
    /// A second such class is an error, and so are an interface extending IAdsManager, an abstract class implementing it, and DefaultAdsManager named where the game has a manager of its own.<br/>
    /// Nothing is written to disk, so nobody can edit it.
    /// </summary>
    [Generator]
    public sealed class RiseOnAdsGenerator : ISourceGenerator {
        private const string PackAssembly = "RiseOn.Ads";
        private const string ManagerType   = "RiseOn.Ads.IAdsManager";
        private const string DefaultType   = "RiseOn.Ads.DefaultAdsManager";

        private static readonly DiagnosticDescriptor notPartial = new(
            "RISEONADS001", "Ads manager not partial", "{0} implements IAdsManager, so it must be a partial class, neither generic nor nested, for the Ads pack to find it and give it Ins",
            "RiseOn.Ads", DiagnosticSeverity.Error, true);

        private static readonly DiagnosticDescriptor notAlone = new(
            "RISEONADS003", "Several ads managers", "{0} implements IAdsManager, and so does {1}; the Ads pack runs one manager, so only one class may",
            "RiseOn.Ads", DiagnosticSeverity.Error, true);

        private static readonly DiagnosticDescriptor subInterface = new(
            "RISEONADS004", "Interface extends IAdsManager", "{0} extends IAdsManager; the manager class implements IAdsManager itself, so no interface may extend it",
            "RiseOn.Ads", DiagnosticSeverity.Error, true);

        private static readonly DiagnosticDescriptor isAbstract = new(
            "RISEONADS005", "Abstract ads manager", "{0} implements IAdsManager but is abstract; the Ads pack makes the manager itself, so it must be a class it can make",
            "RiseOn.Ads", DiagnosticSeverity.Error, true);

        private static readonly DiagnosticDescriptor defaultUsed = new(
            "RISEONADS006", "DefaultAdsManager named beside the game's", "DefaultAdsManager runs only while the project has no ads manager of its own, and {0} is one; call {0} here",
            "RiseOn.Ads", DiagnosticSeverity.Error, true);

        private static readonly DiagnosticDescriptor unsupported = new(
            "RISEONADS007", "Unsupported ads manager declaration", "{0} implements IAdsManager; use an ordinary, non-generic, non-nested partial class with a public parameterless constructor",
            "RiseOn.Ads", DiagnosticSeverity.Error, true);

        private static readonly DiagnosticDescriptor memberCollision = new(
            "RISEONADS008", "Ads manager generated member collision", "{0} conflicts with generated member '{1}'; rename the class or its declared member because Ads generates Ins and a non-generic parameterless RegisterWithRiseOnAds method",
            "RiseOn.Ads", DiagnosticSeverity.Error, true);

        public void Initialize(GeneratorInitializationContext context) {
            context.RegisterForSyntaxNotifications(() => new Receiver());
        }

        public void Execute(GeneratorExecutionContext context) {
            if (context.Compilation.AssemblyName is PackAssembly) return;

            var manager = context.Compilation.GetTypeByMetadataName(ManagerType);
            if (manager == null || context.SyntaxReceiver is not Receiver receiver) return;

            // Every class of this assembly that the pack could run, with the declaration that names it first.
            var found = new Dictionary<INamedTypeSymbol, ClassDeclarationSyntax>(SymbolEqualityComparer.Default);
            var mine  = new List<INamedTypeSymbol>();
            foreach (var declaration in receiver.Interfaces) {
                var model = context.Compilation.GetSemanticModel(declaration.SyntaxTree);
                if (model.GetDeclaredSymbol(declaration) is INamedTypeSymbol type && Implements(type, manager)) {
                    context.ReportDiagnostic(Diagnostic.Create(subInterface, declaration.Identifier.GetLocation(), type.ToDisplayString()));
                }
            }

            foreach (var declaration in receiver.Records) {
                var model = context.Compilation.GetSemanticModel(declaration.SyntaxTree);
                if (model.GetDeclaredSymbol(declaration) is INamedTypeSymbol type && Implements(type, manager)) {
                    context.ReportDiagnostic(Diagnostic.Create(unsupported, declaration.Identifier.GetLocation(), type.ToDisplayString()));
                }
            }

            foreach (var declaration in receiver.Classes) {
                var model = context.Compilation.GetSemanticModel(declaration.SyntaxTree);
                if (model.GetDeclaredSymbol(declaration) is not INamedTypeSymbol type || !Implements(type, manager)) continue;
                if (type.IsAbstract) {
                    context.ReportDiagnostic(Diagnostic.Create(isAbstract, declaration.Identifier.GetLocation(), type.ToDisplayString()));
                    continue;
                }

                if (found.ContainsKey(type)) continue;

                found.Add(type, declaration);
                mine.Add(type);
            }

            // Assemblies this one references can hold one too; sibling assemblies the Editor checks.
            var all = mine.Concat(Referenced(context.Compilation, manager)).ToList();

            // Once the game has its own, DefaultAdsManager.Ins would throw at run time, so a leftover call fails to compile instead.
            if (all.Count > 0 && context.Compilation.GetTypeByMetadataName(DefaultType) is { } fallback) {
                foreach (var name in receiver.DefaultNames) {
                    var model = context.Compilation.GetSemanticModel(name.SyntaxTree);
                    if (SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(name).Symbol, fallback)) {
                        context.ReportDiagnostic(Diagnostic.Create(defaultUsed, name.GetLocation(), all[0].ToDisplayString()));
                    }
                }
            }
            foreach (var type in mine) {
                var declaration = found[type];
                var other       = all.FirstOrDefault(each => !SymbolEqualityComparer.Default.Equals(each, type));
                if (other != null) {
                    context.ReportDiagnostic(Diagnostic.Create(notAlone, declaration.Identifier.GetLocation(), type.ToDisplayString(), other.ToDisplayString()));
                    continue;
                }

                var partial = type.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax()).OfType<ClassDeclarationSyntax>()
                    .All(each => each.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PartialKeyword)));
                if (!partial || type.IsGenericType || type.ContainingType != null) {
                    context.ReportDiagnostic(Diagnostic.Create(notPartial, declaration.Identifier.GetLocation(), type.Name));
                    continue;
                }

                if (!type.InstanceConstructors.Any(ctor => ctor.Parameters.Length == 0 && ctor.DeclaredAccessibility is Accessibility.Public)) {
                    context.ReportDiagnostic(Diagnostic.Create(unsupported, declaration.Identifier.GetLocation(), type.ToDisplayString()));
                    continue;
                }

                // Check the complete symbol, including other partial and generated declarations.
                // A member cannot share its containing type's name either (CS0542).
                var collisions = new[] { "Ins", "RegisterWithRiseOnAds" }
                    .Where(name => type.Name == name || type.GetMembers(name).Any(member =>
                        name == "Ins" || member is not IMethodSymbol method || (method.Arity == 0 && method.Parameters.Length == 0))).ToArray();
                if (collisions.Length > 0) {
                    foreach (var name in collisions) {
                        context.ReportDiagnostic(Diagnostic.Create(memberCollision, declaration.Identifier.GetLocation(), type.ToDisplayString(), name));
                    }
                    continue;
                }

                context.AddSource("RiseOnAdsManager.IAdsManager.g.cs", SourceText.From(Partial(type), Encoding.UTF8));
            }

            // Only assemblies that reference the pack can hold a manager, which keeps the search off the engine's own.
            static IEnumerable<INamedTypeSymbol> Referenced(Compilation compilation, INamedTypeSymbol manager) {
                foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols) {
                    if (assembly.Name is PackAssembly || !assembly.Modules.Any(module => module.ReferencedAssemblySymbols.Any(each => each.Name is PackAssembly))) continue;

                    foreach (var type in Types(assembly.GlobalNamespace)) {
                        if (type.TypeKind is TypeKind.Class && !type.IsAbstract && Implements(type, manager)) yield return type;
                    }
                }

                static IEnumerable<INamedTypeSymbol> Types(INamespaceSymbol space) {
                    foreach (var type in space.GetTypeMembers()) yield return type;
                    foreach (var child in space.GetNamespaceMembers()) {
                        foreach (var type in Types(child)) yield return type;
                    }
                }
            }

            // Sealed, so that no class derives from the game's and turns into a second manager; Ins; and the registration that lets the
            // pack find the class and keeps IL2CPP from stripping it.
            static string Partial(INamedTypeSymbol type) {
                var space  = type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString();
                var indent = space == null ? "" : "    ";
                var code   = new StringBuilder();
                var name   = "@" + type.Name;
                code.Append("// <auto-generated/>\n");
                if (space != null) code.Append($"namespace {space} {{\n");
                // The settings hold it by [SerializeReference], which wants [Serializable] on the class itself.
                if (!IsSerializable(type)) code.Append($"{indent}[global::System.Serializable]\n");
                code.Append($"{indent}sealed partial class {name} {{\n");
                code.Append($"{indent}    /// <summary>The instance the Ads pack runs; throws before the first scene loads.</summary>\n");
                code.Append($"{indent}    public static {name} Ins => global::RiseOn.Ads.AdsSdk.GetManager<{name}>();\n\n");
                code.Append($"{indent}    [global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.AfterAssembliesLoaded)]\n");
                code.Append($"{indent}    private static void RegisterWithRiseOnAds() {{\n");
                code.Append($"{indent}        global::RiseOn.Ads.AdsSdk.Register(typeof({name}), () => new {name}());\n");
                code.Append($"{indent}    }}\n");
                code.Append($"{indent}}}\n");
                if (space != null) code.Append("}\n");
                return code.ToString();

                // A second [Serializable] would not compile.
                static bool IsSerializable(INamedTypeSymbol type) {
                    return type.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == "System.SerializableAttribute");
                }
            }
        }

        private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol root) {
            return type.AllInterfaces.Contains(root, SymbolEqualityComparer.Default);
        }

        private sealed class Receiver : ISyntaxReceiver {
            public readonly List<ClassDeclarationSyntax> Classes = new();
            public readonly List<RecordDeclarationSyntax> Records = new();
            public readonly List<InterfaceDeclarationSyntax> Interfaces = new();
            public readonly List<IdentifierNameSyntax> DefaultNames = new();

            public void OnVisitSyntaxNode(SyntaxNode node) {
                switch (node) {
                    case ClassDeclarationSyntax { BaseList: not null } declaration:
                        Classes.Add(declaration);
                        break;
                    case RecordDeclarationSyntax { BaseList: not null } record:
                        Records.Add(record);
                        break;
                    case InterfaceDeclarationSyntax { BaseList: not null } declaration:
                        Interfaces.Add(declaration);
                        break;
                    case IdentifierNameSyntax name when name.Identifier.ValueText == "DefaultAdsManager":
                        DefaultNames.Add(name);
                        break;
                }
            }
        }
    }
}