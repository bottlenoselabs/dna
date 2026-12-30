// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaPlatform0002;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NativeFunctionAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaPlatform0002";

    private const string ScriptsFolder = "/src/cs/scripts/";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Only Bedrock should declare native functions",
        "'{0}' is a native function, so declare it in Dna.Framework.Bedrock, or in the project next to it for its driver",
        "bottlenoselabs.Dna.Platform",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#platform-rules");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        var assembly = context.Compilation.Assembly;
        if (BedrockAssemblies.Contains(assembly) || BedrockAssemblies.IsTest(assembly))
        {
            return;
        }

        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeLocalFunction, SyntaxKind.LocalFunctionStatement);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        if (method.Modifiers.Any(SyntaxKind.ExternKeyword) || HasLibraryImport(context, method.AttributeLists))
        {
            Report(context, method.Identifier);
        }
    }

    private static void AnalyzeLocalFunction(SyntaxNodeAnalysisContext context)
    {
        var function = (LocalFunctionStatementSyntax)context.Node;
        if (function.Modifiers.Any(SyntaxKind.ExternKeyword))
        {
            Report(context, function.Identifier);
        }
    }

    private static bool HasLibraryImport(SyntaxNodeAnalysisContext context, SyntaxList<AttributeListSyntax> attributeLists)
    {
        return attributeLists
            .SelectMany(list => list.Attributes)
            .Select(attribute => context.SemanticModel.GetTypeInfo(attribute, context.CancellationToken).Type)
            .Any(type => type?.ToDisplayString() == "System.Runtime.InteropServices.LibraryImportAttribute");
    }

    private static bool IsInScript(SyntaxNodeAnalysisContext context)
    {
        return context.Node.SyntaxTree.FilePath.Replace('\\', '/').Contains(ScriptsFolder);
    }

    private static void Report(SyntaxNodeAnalysisContext context, SyntaxToken name)
    {
        if (IsInScript(context))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Descriptor, name.GetLocation(), name.ValueText));
    }
}
