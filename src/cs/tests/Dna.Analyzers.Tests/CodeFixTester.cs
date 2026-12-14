// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace bottlenoselabs.Dna.Analyzers.Tests;

internal sealed class CodeFixTester(
    DiagnosticAnalyzer analyzer,
    CodeFixProvider provider)
{
    public static Document CreateDocument(
        string code,
        string editorConfig = "")
    {
#pragma warning disable CA2000
        var workspace = new AdhocWorkspace();
#pragma warning restore CA2000
        var project = workspace.AddProject("Test", LanguageNames.CSharp)
            .WithParseOptions(new CSharpParseOptions(LanguageVersion.Latest))
            .WithMetadataReferences([MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
        var folder = Path.GetTempPath();
        project = project.AddAnalyzerConfigDocument(".editorconfig", SourceText.From($"root = true\n[*.cs]\n{editorConfig}\n"), filePath: Path.Combine(folder, ".editorconfig")).Project;
        return project.AddDocument("Test.cs", code, filePath: Path.Combine(folder, "Test.cs"));
    }

    public static async Task<Document> ApplyAsync(
        Document document,
        CodeAction action)
    {
        var operations = await action.GetOperationsAsync(TestContext.Current.CancellationToken);
        var solution = Assert.Single(operations.OfType<ApplyChangesOperation>()).ChangedSolution;
        return solution.GetDocument(document.Id)!;
    }

    public async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(Document document)
    {
        var compilation = await document.Project.GetCompilationAsync(TestContext.Current.CancellationToken);
        var diagnostics = await compilation!
            .WithAnalyzers([analyzer], document.Project.AnalyzerOptions)
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);
        return [.. diagnostics.OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)];
    }

    public async Task<Document> FixAllAsync(Document document)
    {
        var context = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            codeActionEquivalenceKey: null,
            provider.FixableDiagnosticIds,
            new CodeFixDiagnostics(await GetDiagnosticsAsync(document)),
            TestContext.Current.CancellationToken);
        var action = await provider.GetFixAllProvider()!.GetFixAsync(context);
        return await ApplyAsync(document, action!);
    }

    public async Task<string> FixAllAsync(string code)
    {
        var document = await FixAllAsync(CreateDocument(code));
        return (await document.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
    }
}
