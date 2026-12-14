// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace bottlenoselabs.Dna.Analyzers.DnaReadability0001;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ParameterLinesCodeFixProvider))]
[Shared]
public sealed class ParameterLinesCodeFixProvider : DocumentCodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => [ParameterLinesAnalyzer.DiagnosticId];

    protected override string Title => "Put each parameter on its own line";

    protected override async Task<Document> FixAsync(
        Document document,
        ImmutableArray<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var indentation = await SourceLines.GetIndentationUnitAsync(document, cancellationToken).ConfigureAwait(false);
        var changes = diagnostics
            .Select(diagnostic => root!.FindToken(diagnostic.Location.SourceSpan.Start).Parent!)
            .SelectMany(declaration => GetChanges(declaration, text, indentation));
        return document.WithText(text.WithChanges(changes.OrderBy(change => change.Span.Start)));
    }

    private static IEnumerable<TextChange> GetChanges(
        SyntaxNode declaration,
        SourceText text,
        string indentation)
    {
        var list = declaration.ChildNodes().OfType<BaseParameterListSyntax>().Single();
        var firstToken = declaration.ChildNodesAndTokens().First(child => !child.IsKind(SyntaxKind.AttributeList));
        var parameterIndentation = SourceLines.GetIndentation(text, firstToken.SpanStart) + indentation;
        foreach (var parameter in list.Parameters)
        {
            var start = parameter.GetFirstToken().GetPreviousToken().Span.End;
            var lineBreak = SourceLines.GetLineBreak(text);
            if (ParameterLinesAnalyzer.IsOnNewLine(parameter))
            {
                start = text.Lines.GetLineFromPosition(parameter.SpanStart).Start;
                lineBreak = string.Empty;
            }

            var end = start + SourceLines.CountSpaces(text, start);
            yield return new TextChange(TextSpan.FromBounds(start, end), lineBreak + parameterIndentation);
        }
    }
}
