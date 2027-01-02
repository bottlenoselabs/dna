// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Generators;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UsesOnlyArgumentsAnalyzer : DiagnosticAnalyzer
{
    public const string Id = "DnaEntities0004";

    private static readonly DiagnosticDescriptor UsesMore = new(
        Id,
        "A function that uses more than its arguments",
        "'{0}' is marked with [UsesOnlyArguments], but '{1}' {2}, so systems that use it at the same time could change the same data: change it, or take the mark away",
        "bottlenoselabs.Dna.Entities",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#entity-rules",
        customTags: WellKnownDiagnosticTags.NotConfigurable);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [UsesMore];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
    }

    private static void AnalyzeType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (!SystemAccessTypes.UsesOnlyArguments(type))
        {
            return;
        }

        Report(
            context,
            type,
            type,
            SystemAccessReader.FindUseOfMoreThanArguments(type, context.Compilation, context.CancellationToken));
        foreach (var function in GetFunctions(type))
        {
            Report(
                context,
                type,
                function,
                SystemAccessReader.FindUseOfMoreThanArguments(function, context.Compilation, context.CancellationToken));
        }
    }

    private static void Report(
        SymbolAnalysisContext context,
        INamedTypeSymbol type,
        ISymbol user,
        SystemAccessFinding? finding)
    {
        if (finding != null)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                UsesMore,
                finding.Place ?? type.Locations[0],
                type.Name,
                user.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                finding.What));
        }
    }

    private static IEnumerable<IMethodSymbol> GetFunctions(INamedTypeSymbol type)
    {
        var ofInterfaces = type.AllInterfaces
            .SelectMany(static x => x.GetMembers())
            .Select(type.FindImplementationForInterfaceMember)
            .OfType<IMethodSymbol>()
            .Where(static x => !SystemAccessTypes.IsBelowEntities(x.ContainingAssembly));
        return type.GetMembers()
            .Where(CanBeCalled)
            .Concat(ofInterfaces)
            .OfType<IMethodSymbol>()
            .Distinct<IMethodSymbol>(SymbolEqualityComparer.Default);
    }

    private static bool CanBeCalled(ISymbol member)
    {
        return member.DeclaredAccessibility != Accessibility.Private || member is IMethodSymbol { ExplicitInterfaceImplementations.IsEmpty: false };
    }
}
