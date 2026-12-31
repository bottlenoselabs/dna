// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0024;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DrawJobAnalyzer : DiagnosticAnalyzer
{
    public const string InterfaceName = "bottlenoselabs.Dna.Framework.IDrawJob";

    public static readonly ImmutableArray<string> EntityTypeNames =
    [
        "bottlenoselabs.Dna.Framework.World",
        "bottlenoselabs.Dna.Framework.WorldList",
        "bottlenoselabs.Dna.Framework.Entity",
        "bottlenoselabs.Dna.Framework.EntityQuery",
        "bottlenoselabs.Dna.Framework.EntityTable"
    ];

    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.CreateError(
        "DnaGame0024",
        "A draw job uses no entities",
        "The draw job '{0}' reaches entities through '{1}', and the next update changes them while it draws: give it a copy without them, in the frame's memory",
        WellKnownDiagnosticTags.CompilationEnd);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        var drawJob = context.Compilation.GetTypeByMetadataName(InterfaceName);
        var draw = drawJob?.GetMembers("Draw").FirstOrDefault();
        if (drawJob == null || draw == null)
        {
            return;
        }

        var jobs = GetStructs(context.Compilation.Assembly.GlobalNamespace)
            .Where(x => x.AllInterfaces.Contains(drawJob, SymbolEqualityComparer.Default))
            .ToImmutableArray();
        if (jobs.IsEmpty)
        {
            return;
        }

        var access = new EntityAccess([.. EntityTypeNames.Select(context.Compilation.GetTypeByMetadataName).OfType<INamedTypeSymbol>()]);
        var functions = new ConcurrentDictionary<ISymbol, DrawFunction>(SymbolEqualityComparer.Default);
        context.RegisterOperationBlockAction(x => functions.TryAdd(x.OwningSymbol, new DrawFunction(x.OperationBlocks, access)));
        context.RegisterCompilationEndAction(x =>
        {
            foreach (var job in jobs)
            {
                if (!ReportFields(x, job, access) && job.FindImplementationForInterfaceMember(draw) is { } jobsDraw)
                {
                    ReportCode(
                        x,
                        job,
                        jobsDraw,
                        functions);
                }
            }
        });
    }

    private static IEnumerable<INamedTypeSymbol> GetStructs(INamespaceOrTypeSymbol container)
    {
        var members = container.GetMembers().OfType<INamespaceOrTypeSymbol>();
        var inner = members.SelectMany(GetStructs);
        return container is INamedTypeSymbol { TypeKind: TypeKind.Struct } type ? inner.Append(type) : inner;
    }

    private static bool ReportFields(
        CompilationAnalysisContext context,
        INamedTypeSymbol job,
        EntityAccess access)
    {
        var isReported = false;
        foreach (var field in job.GetMembers().OfType<IFieldSymbol>().Where(static x => !x.IsStatic))
        {
            if (access.FindInFields(field.Type) is { } found)
            {
                var declared = GameCodeStaticFields.GetDeclared(field);
                context.ReportDiagnostic(Diagnostic.Create(Descriptor, declared.Locations[0], job.Name, found));
                isReported = true;
            }
        }

        return isReported;
    }

    private static void ReportCode(
        CompilationAnalysisContext context,
        INamedTypeSymbol job,
        ISymbol draw,
        ConcurrentDictionary<ISymbol, DrawFunction> functions)
    {
        var visited = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var pending = new Stack<ISymbol>([draw]);
        while (pending.Count > 0)
        {
            var called = pending.Pop();
            var symbol = called is IMethodSymbol { PartialImplementationPart: { } part } ? part : called;
            if (!visited.Add(symbol) || !functions.TryGetValue(symbol, out var function))
            {
                continue;
            }

            if (function.FirstUse != null)
            {
                context.ReportDiagnostic(Diagnostic.Create(Descriptor, function.FirstUse.Syntax.GetLocation(), job.Name, function.UsedName));
            }

            foreach (var next in function.Calls)
            {
                pending.Push(next);
            }
        }
    }
}
