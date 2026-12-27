// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaReadability0004;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LoopCallsAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaReadability0004";

    private const int MaximumCallCount = 1;

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "A foreach should have at most one call",
        "This foreach has {0} calls: put what it goes over in a local variable first",
        "bottlenoselabs.Dna.Readability",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#readability-rules");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.ForEachStatement, SyntaxKind.ForEachVariableStatement);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var expression = ((CommonForEachStatementSyntax)context.Node).Expression;
        var nodes = expression.DescendantNodesAndSelf(static node => node is not AnonymousFunctionExpressionSyntax);
        var callCount = nodes.OfType<InvocationExpressionSyntax>().Count();
        if (callCount > MaximumCallCount)
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, expression.GetLocation(), callCount));
        }
    }
}
