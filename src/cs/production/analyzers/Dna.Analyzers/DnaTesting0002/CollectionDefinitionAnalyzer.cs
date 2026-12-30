// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaTesting0002;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CollectionDefinitionAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaTesting0002";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "A collection of tests should be kept apart from the others",
        "No class in this project has [CollectionDefinition] with DisableParallelization = true for '{0}', so its tests run at the same time as other collections: add it to one of the collection's classes",
        "bottlenoselabs.Dna.Testing",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#testing-rules",
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        var uses = new ConcurrentBag<AttributeData>();
        var definedNames = new ConcurrentBag<string?>();
        context.RegisterSymbolAction(x => Add(x.Symbol, uses, definedNames), SymbolKind.NamedType);
        context.RegisterCompilationEndAction(x => Report(x, uses, definedNames));
    }

    private static void Add(
        ISymbol type,
        ConcurrentBag<AttributeData> uses,
        ConcurrentBag<string?> definedNames)
    {
        foreach (var attribute in type.GetAttributes())
        {
            switch (attribute.AttributeClass?.ToDisplayString())
            {
                case "Xunit.CollectionAttribute" when GetName(attribute) != null:
                    uses.Add(attribute);
                    break;
                case "Xunit.CollectionDefinitionAttribute" when IsKeptApart(attribute):
                    definedNames.Add(GetName(attribute));
                    break;
            }
        }
    }

    private static void Report(
        CompilationAnalysisContext context,
        ConcurrentBag<AttributeData> uses,
        ConcurrentBag<string?> definedNames)
    {
        foreach (var use in uses)
        {
            var name = GetName(use);
            if (!definedNames.Contains(name))
            {
                var location = use.ApplicationSyntaxReference!.GetSyntax(context.CancellationToken).GetLocation();
                context.ReportDiagnostic(Diagnostic.Create(Descriptor, location, name));
            }
        }
    }

    private static bool IsKeptApart(AttributeData definition)
    {
        return definition.NamedArguments.Any(static x => x is { Key: "DisableParallelization", Value.Value: true });
    }

    private static string? GetName(AttributeData attribute)
    {
        return attribute.ConstructorArguments.FirstOrDefault().Value as string;
    }
}
