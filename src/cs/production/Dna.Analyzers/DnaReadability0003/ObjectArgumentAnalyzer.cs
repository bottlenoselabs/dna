// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaReadability0003;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ObjectArgumentAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaReadability0003";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "An object should be made before the call that uses it",
        "This makes an object with {0} properties inside a call: put it in a local variable first",
        "bottlenoselabs.Dna.Readability",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/01-compiler-rules.md#readability-rules");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, ObjectInitializers.ExpressionKinds);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        if (ObjectInitializers.GetWithSeveralMembers(context.Node) is { } initializer && IsArgument(context.Node) && CanHaveLocal(context.Node))
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, ObjectInitializers.GetLocation(context.Node), initializer.Expressions.Count));
        }
    }

    private static bool IsArgument(SyntaxNode expression)
    {
        var node = expression;
        while (node.Parent is ParenthesizedExpressionSyntax or CastExpressionSyntax or ConditionalExpressionSyntax)
        {
            node = node.Parent;
        }

        return node.Parent is ArgumentSyntax { Parent: BaseArgumentListSyntax };
    }

    private static bool CanHaveLocal(SyntaxNode expression)
    {
        foreach (var ancestor in expression.Ancestors())
        {
            switch (ancestor)
            {
                case StatementSyntax or AnonymousFunctionExpressionSyntax or ArrowExpressionClauseSyntax:
                    return true;
                case ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax or MemberDeclarationSyntax:
                    return false;
                default:
                    break;
            }
        }

        return false;
    }
}
