// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaReadability0002;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MemberLinesAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaReadability0002";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Properties of a new object should each be on their own line",
        "This sets {0} properties: put each on its own line, and the braces too",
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

    internal static bool IsOnNewLine(SyntaxToken token)
    {
        var lines = token.SyntaxTree!.GetText().Lines;
        var previous = token.GetPreviousToken();
        return lines.GetLineFromPosition(previous.Span.End).LineNumber != lines.GetLineFromPosition(token.SpanStart).LineNumber;
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        if (ObjectInitializers.GetWithSeveralMembers(context.Node) is { } initializer && !IsOnLines(initializer))
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, ObjectInitializers.GetLocation(context.Node), initializer.Expressions.Count));
        }
    }

    private static bool IsOnLines(InitializerExpressionSyntax initializer)
    {
        return IsOnNewLine(initializer.OpenBraceToken) &&
               IsOnNewLine(initializer.CloseBraceToken) &&
               initializer.Expressions.All(member => IsOnNewLine(member.GetFirstToken()));
    }
}
