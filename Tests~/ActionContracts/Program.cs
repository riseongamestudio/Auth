﻿using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.RegularExpressions;

internal static class Program {
    private sealed record Pack(string Name, string Contract, string[] Fields);
    private static readonly Pack[] packs = {
        new("Auth", "Editor/Settings/AuthActions.cs", new[] { "UseGoogleDefault", "DeferProfileCreation" }),
        new("Friends", "Editor/Settings/FriendsActions.cs", new[] { "PreviewReason", "ApplyReason", "DiscardReason" }),
        new("Leaderboard", "Runtime/Catalog/LeaderboardActions.cs", new[] { "PreviewRenames", "RefactorUsages", "ApplyCatalog", "DiscardCatalog" })
    };
    private static readonly Regex action = new(@"\b(Apply|Revert|Discard|Preview|Refactor)\b");
    private static int Main(string[] args) {
        try {
            if (args.Length is 0 && Environment.GetEnvironmentVariable("AUTH_CONTRACT_FRIENDS") is { Length: > 0 } friends && Environment.GetEnvironmentVariable("AUTH_CONTRACT_LEADERBOARD") is { Length: > 0 } leaderboard) args = new[] { Directory.GetCurrentDirectory(), friends, leaderboard };
            if (args.Length is not 3) throw new ArgumentException("Pass the Auth, Friends, and Leaderboard repository roots, in that order.");
            var mutations = 0;
            for (var i = 0; i < packs.Length; i++) {
                var pack = packs[i]; var root = Path.GetFullPath(args[i]);
                var sources = Files(root, ".cs").ToDictionary(p => p, File.ReadAllText);
                var docs = Files(root, ".md").ToDictionary(p => p, File.ReadAllText);
                RequireClean(Check(pack, root, sources, docs));
                var apiDocs = new Dictionary<string, string>(docs) {
                    [Path.Combine(root, "NewConcept/Api.md")] = "Use `IssueService.Preview(id, json)` then `AuthValidation.Apply` through the registered action."
                };
                RequireClean(Check(pack, root, sources, apiDocs));
                var contract = Path.GetFullPath(Path.Combine(root, pack.Contract));
                var unit = CSharpSyntaxTree.ParseText(sources[contract]);
                var label = unit.GetRoot().DescendantNodes().OfType<VariableDeclaratorSyntax>().Single(v => v.Identifier.ValueText == pack.Fields[0]).Initializer.Value.ToString();
                // Inject at unlisted/new paths too: regressions must not depend on a hand-maintained file list.
                foreach (var surface in new[] { "Editor/Settings/NewPage.cs", "Runtime/Debug/NewMenu.cs", "Runtime/NewSdk.cs", "Editor/Generation/NewHeader.cs" }) {
                    var mutated = new Dictionary<string, string>(sources) {
                        [Path.Combine(root, surface)] = "class Injected { string value = " + label + "; }"
                    };
                    Reject(Check(pack, root, mutated, docs), pack.Name + "/" + surface); mutations++;
                }
                var undo = new Dictionary<string, string>(sources) {
                    [Path.Combine(root, "Editor/NewUndo.cs")] = "class Injected { void Save() { UnityEditor.Undo.RecordObject(null, \"Apply old scope\"); } }"
                };
                Reject(Check(pack, root, undo, docs), pack.Name + " Undo alias"); mutations++;
                var prose = new Dictionary<string, string>(docs) { [Path.Combine(root, "NewConcept/README.md")] = "Dev chọn Apply ở trang settings." };
                Reject(Check(pack, root, sources, prose), pack.Name + " new documentation"); mutations++;
                foreach (var newline in new[] { "\n", "\r\n" }) {
                    var changelog = Path.Combine(root, "NewConcept/CHANGELOG.md");
                    var history = "## [1.1.0]" + newline + "Dev chọn Revert." + newline;
                    var released = "## [1.0.0]" + newline + "Dev chọn Discard.";
                    var current = "## [Unreleased]" + newline + "Dev chọn Apply ở trang settings." + newline;
                    var unreleased = new Dictionary<string, string>(docs) { [changelog] = history + current + released };
                    Reject(Check(pack, root, sources, unreleased), pack.Name + " unreleased changelog"); mutations++;
                    unreleased[changelog] = history + "## [Unreleased]" + newline + "Dev đọc tên thao tác trong README." + newline + released;
                    RequireClean(Check(pack, root, sources, unreleased));
                }
                var renamed = new Dictionary<string, string>(sources) { [contract] = sources[contract].Replace(label, "\"Apply renamed scope\"") };
                Reject(Check(pack, root, renamed, docs), pack.Name + " contract renamed without docs"); mutations++;
                var unbound = new Dictionary<string, string>(sources) {
                    [Path.Combine(root, "Editor/Unbound.cs")] = "class Injected { string value = " + pack.Name + "Actions.Missing; }"
                };
                Reject(Check(pack, root, unbound, docs), pack.Name + " unresolved action reference"); mutations++;
                foreach (var expression in new[] { "$\"Apply {1}\"", "\"\\u0041pply old scope\"" }) {
                    var escaped = new Dictionary<string, string>(sources) { [Path.Combine(root, "Runtime/Encoded.cs")] = "class Injected { string value = " + expression + "; }" };
                    Reject(Check(pack, root, escaped, docs), pack.Name + " encoded/interpolated action"); mutations++;
                }
                Console.WriteLine($"PASS {pack.Name}: {sources.Count} source files, {docs.Count} documents, all action references bound to the contract.");
            }
            Console.WriteLine($"PASS {mutations} mutation checks: copied labels, Undo aliases, new source/docs, unreleased changelogs, contract drift, and unresolved symbols rejected.");
            Console.WriteLine("PASS 6 changelog boundary checks: released sections before and after Unreleased remain excluded with LF and CRLF.");
            Console.WriteLine("PASS 3 API documentation checks: qualified code references remain distinct from UI action labels.");
            return 0;
        } catch (Exception error) { Console.Error.WriteLine(error); return 1; }

        static IEnumerable<string> Files(string root, string extension) {
            return Directory.EnumerateFiles(root, "*" + extension, SearchOption.AllDirectories).Where(p => !Path.GetRelativePath(root, p).Split(Path.DirectorySeparatorChar).Any(part => part is ".git" or "bin" or "obj" or ".riseon-cache" || extension is ".cs" && part is ("Tests" or "Tests~")));
        }

        static void RequireClean(List<string> errors) { if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors)); }

        static void Reject(List<string> errors, string mutation) { if (errors.Count is 0) throw new InvalidOperationException("Mutation escaped: " + mutation); }
    }

    private static List<string> Check(Pack pack, string root, Dictionary<string, string> sources, Dictionary<string, string> docs) {
        docs = docs.ToDictionary(pair => pair.Key, pair => ReadCurrentDocumentation(pair.Key, pair.Value));
        return new[] { "UNITY_EDITOR", "UNITY_ANDROID", "UNITY_IOS", "UNITY_STANDALONE_WIN" }.SelectMany(profile => CheckProfile(pack, root, sources, docs, profile)).ToList();
        static string ReadCurrentDocumentation(string path, string text) {
            if (Path.GetFileName(path) is not "CHANGELOG.md") return text;
            return Regex.Match(text, @"(?ms)^## \[Unreleased\][^\r\n]*(?:\r?\n|\z)(?<body>.*?)(?=^## \[|\z)").Groups["body"].Value;
        }

        static List<string> CheckProfile(Pack pack, string root, Dictionary<string, string> sources, Dictionary<string, string> docs, string profile) {
            var errors = new List<string>();
            var options = new CSharpParseOptions(preprocessorSymbols: new[] { profile, "ODIN_INSPECTOR_4_1", "DEBUG_TOOLS" });
            var trees = sources.Select(pair => CSharpSyntaxTree.ParseText(pair.Value, options, pair.Key)).ToArray();
            foreach (var tree in trees) errors.AddRange(tree.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error).Select(d => d.ToString()));
            // Only the local constant symbols are needed; Unity and vendor assemblies are not loaded.
            var compilation = CSharpCompilation.Create("ActionContract", trees, new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) });
            var contract = trees.Single(t => t.FilePath == Path.GetFullPath(Path.Combine(root, pack.Contract)));
            var model = compilation.GetSemanticModel(contract);
            var fields = contract.GetRoot().DescendantNodes().OfType<VariableDeclaratorSyntax>().Select(v => model.GetDeclaredSymbol(v)).OfType<IFieldSymbol>().Where(f => pack.Fields.Contains(f.Name)).ToArray();
            if (fields.Length != pack.Fields.Length || fields.Any(f => !f.IsConst || f.ConstantValue is not string)) { errors.Add(pack.Name + ": invalid action contract"); return errors; }
            var labels = fields.Select(f => (string)f.ConstantValue).OrderByDescending(s => s.Length).ToArray();
            if (labels.Distinct().Count() != labels.Length) errors.Add(pack.Name + ": ambiguous action labels");
            var used = new HashSet<string>();
            foreach (var tree in trees.Where(t => t != contract)) {
                var semantic = compilation.GetSemanticModel(tree);
                var literals = tree.GetRoot().DescendantNodes().OfType<LiteralExpressionSyntax>().Where(n => n.IsKind(SyntaxKind.StringLiteralExpression)).Select(n => n.Token.ValueText)
                    .Concat(tree.GetRoot().DescendantNodes().OfType<InterpolatedStringTextSyntax>().Select(n => n.TextToken.ValueText));
                foreach (var value in literals) {
                    if (labels.Any(value.Contains) || action.IsMatch(value)) errors.Add(tree.FilePath + ": action text must reference " + pack.Name + "Actions: " + value);
                }
                foreach (var reference in tree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>().Where(n => n.Expression.ToString().EndsWith(pack.Name + "Actions", StringComparison.Ordinal))) {
                    var symbol = semantic.GetSymbolInfo(reference).Symbol as IFieldSymbol;
                    if (symbol == null || !symbol.IsConst || symbol.ContainingType.Name != pack.Name + "Actions" || !symbol.Locations.Any(l => l.SourceTree == contract)) errors.Add(tree.FilePath + ": unbound action " + reference);
                    else used.Add(symbol.Name);
                }
            }
            foreach (var field in fields) if (!used.Contains(field.Name)) errors.Add(pack.Name + ": unused action " + field.Name);
            foreach (var label in labels) if (!docs.Values.Any(text => text.Contains(label))) errors.Add(pack.Name + ": action missing from documentation: " + label);
            foreach (var pair in docs) {
                var remaining = pair.Value;
                foreach (var label in labels) remaining = remaining.Replace(label, "");
                // Qualified API names in code spans are not alternative UI action labels.
                // Leave prose, unqualified labels and all source string checks strict.
                remaining = Regex.Replace(remaining, @"`(?:[A-Za-z_]\w*\.)+[A-Za-z_]\w*(?:\([^`\r\n]*\))?`", "");
                if (action.IsMatch(remaining)) errors.Add(pair.Key + ": undocumented action alias: " + action.Match(remaining).Value);
            }
            return errors;
        }
    }

}