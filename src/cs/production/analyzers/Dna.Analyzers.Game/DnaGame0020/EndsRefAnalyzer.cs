// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0020;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EndsRefAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Stale = GameCodeDescriptors.Create(
        "DnaGame0020",
        "A ref isn't used after its item moved or ended",
        "'{0}' ends refs into '{1}', but '{2}' is from before it and is used on line {3}: finish with it first, take it again, or copy it",
        WellKnownDiagnosticTags.CompilationEnd);

    public static readonly DiagnosticDescriptor MissingMark = GameCodeDescriptors.Create(
        "DnaGame0021",
        "A function that ends refs says so",
        "'{0}' ends refs into '{1}', and other projects can call it: put [EndsRef] on '{2}'",
        WellKnownDiagnosticTags.CompilationEnd);

    public static readonly DiagnosticDescriptor ReadLate = GameCodeDescriptors.Create(
        "DnaGame0022",
        "A function reads what it's given before it ends refs",
        "'{0}' reads '{1}' after it changed entities, and '{1}' can be part of one: copy it first",
        WellKnownDiagnosticTags.CompilationEnd);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Stale, MissingMark, ReadLate];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        var functions = new ConcurrentBag<RefFunction>();
        context.RegisterOperationBlockAction(x => Add(x, functions));
        context.RegisterCompilationEndAction(x => Report(x, functions));
    }

    private static void Add(OperationBlockAnalysisContext context, ConcurrentBag<RefFunction> functions)
    {
        var body = context.OperationBlocks.FirstOrDefault(static x => x is IBlockOperation or IMethodBodyOperation);
        if (context.OwningSymbol is IMethodSymbol symbol && body != null)
        {
            functions.Add(new RefFunction(symbol, context.GetControlFlowGraph(body)));
        }
    }

    private static void Report(CompilationAnalysisContext context, ConcurrentBag<RefFunction> functions)
    {
        var sorted = functions.OrderBy(static x => x.Symbol.ToDisplayString(), StringComparer.Ordinal);
        var bySymbol = sorted.ToDictionary<RefFunction, ISymbol>(static x => x.Symbol, SymbolEqualityComparer.Default);
        var places = new PlaceFinder(bySymbol);
        var endedRefs = new EndedRefs(bySymbol, places);
        endedRefs.FollowCalls();

        var reports = new RefReports(places, endedRefs, context.ReportDiagnostic);
        foreach (var function in bySymbol.Values)
        {
            reports.Report(function);
        }
    }
}
