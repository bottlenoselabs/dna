// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaTesting0003;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PublicTestAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaTesting0003";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "A test should be public",
        "'{0}' is a test, so make it public: Zero C# never runs one that isn't",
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
        if (method.DeclaredAccessibility != Accessibility.Public && TestMethods.IsTest(method))
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, method.Locations[0], method.Name));
        }
    }
}
