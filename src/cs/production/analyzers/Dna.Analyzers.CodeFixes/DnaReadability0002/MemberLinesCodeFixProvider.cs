// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace bottlenoselabs.Dna.Analyzers.DnaReadability0002;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MemberLinesCodeFixProvider))]
[Shared]
public sealed class MemberLinesCodeFixProvider : DocumentCodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => [MemberLinesAnalyzer.DiagnosticId];

    protected override string Title => "Put each property on its own line";

    protected override async Task<Document> FixAsync(
        Document document,
        ImmutableArray<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var indentationUnit = await SourceLines.GetIndentationUnitAsync(document, cancellationToken).ConfigureAwait(false);
        var indentations = new Dictionary<SyntaxNode, string>();
        var changes = new List<TextChange>();
        foreach (var diagnostic in diagnostics.OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start))
        {
            var keyword = root!.FindToken(diagnostic.Location.SourceSpan.Start);
            var initializer = ObjectInitializers.GetWithSeveralMembers(keyword.Parent!)!;
            var indentation = GetIndentation(keyword, text, indentations);
            var memberIndentation = indentation + indentationUnit;
            changes.Add(BreakBefore(initializer.OpenBraceToken, text, indentation));
            foreach (var member in initializer.Expressions)
            {
                indentations[member] = memberIndentation;
                changes.Add(BreakAfterSeparator(member.GetFirstToken(), text, memberIndentation));
            }

            changes.Add(BreakBefore(initializer.CloseBraceToken, text, indentation));
        }

        return document.WithText(text.WithChanges(changes.OrderBy(change => change.Span.Start)));
    }

    private static string GetIndentation(
        SyntaxToken keyword,
        SourceText text,
        Dictionary<SyntaxNode, string> indentations)
    {
        var line = text.Lines.GetLineFromPosition(keyword.SpanStart).LineNumber;
        var assignments = keyword.Parent!.Ancestors().OfType<AssignmentExpressionSyntax>();
        foreach (var assignment in assignments)
        {
            if (indentations.TryGetValue(assignment, out var indentation) && text.Lines.GetLineFromPosition(assignment.SpanStart).LineNumber == line)
            {
                return indentation;
            }
        }

        return SourceLines.GetIndentation(text, keyword.SpanStart);
    }

    private static TextChange BreakBefore(
        SyntaxToken token,
        SourceText text,
        string indentation)
    {
        var start = token.SpanStart - SourceLines.CountSpacesBefore(text, token.SpanStart);
        var lineBreak = MemberLinesAnalyzer.IsOnNewLine(token) ? string.Empty : SourceLines.GetLineBreak(text);
        return new TextChange(TextSpan.FromBounds(start, token.SpanStart), lineBreak + indentation);
    }

    private static TextChange BreakAfterSeparator(
        SyntaxToken token,
        SourceText text,
        string indentation)
    {
        if (MemberLinesAnalyzer.IsOnNewLine(token))
        {
            return BreakBefore(token, text, indentation);
        }

        var start = token.GetPreviousToken().Span.End;
        var end = start + SourceLines.CountSpaces(text, start);
        return new TextChange(TextSpan.FromBounds(start, end), SourceLines.GetLineBreak(text) + indentation);
    }
}
