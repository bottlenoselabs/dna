// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0018;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LargeStaticFieldAnalyzer : DiagnosticAnalyzer
{
    public const int MaximumSize = 64;

    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.Create(
        "DnaGame0018",
        "Static fields are small",
        "The static field '{0}' is {1} bytes, more than the {2} that one can have: keep it in DNA's memory");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        if (GameCodeOptions.IsEnabled(context.Options))
        {
            context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
        }
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        foreach (var field in GameCodeStaticFields.Get((INamedTypeSymbol)context.Symbol))
        {
            if (TypeLayouts.TryGet(field.Type, out var layout) && layout.Size > MaximumSize)
            {
                var declared = GameCodeStaticFields.GetDeclared(field);
                GameCodeReports.Report(context, declared, Descriptor, declared.Name, layout.Size, MaximumSize);
            }
        }
    }
}
