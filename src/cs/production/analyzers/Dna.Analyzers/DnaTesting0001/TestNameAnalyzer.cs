// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaTesting0001;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TestNameAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaTesting0001";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "A test's name should say Given, When and Then",
        "'{0}' is a test, so name it Given…_When…_Then…, or When…_Then… when there's nothing to set up",
        "bottlenoselabs.Dna.Testing",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#testing-rules");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeMethod, SymbolKind.Method);
    }

    private static void AnalyzeMethod(SymbolAnalysisContext context)
    {
        var method = context.Symbol;
        if (IsTest(method) && !IsTestName(method.Name))
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, method.Locations[0], method.Name));
        }
    }

    private static bool IsTest(ISymbol method)
    {
        return method.GetAttributes().Any(attribute => IsTestAttribute(attribute.AttributeClass));
    }

    private static bool IsTestAttribute(INamedTypeSymbol? type)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            if (current.ToDisplayString() is "Xunit.FactAttribute" or "bottlenoselabs.Dna.Testing.FactAttribute" or "bottlenoselabs.Dna.Testing.TheoryAttribute")
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsTestName(string name)
    {
        var parts = name.Split('_');
        return parts.Length switch
        {
            2 => IsPart(parts[0], "When") && IsPart(parts[1], "Then"),
            3 => IsPart(parts[0], "Given") && IsPart(parts[1], "When") && IsPart(parts[2], "Then"),
            _ => false
        };
    }

    private static bool IsPart(string part, string word)
    {
        return part.Length > word.Length && part.StartsWith(word, StringComparison.Ordinal) && !char.IsLower(part[word.Length]);
    }
}
