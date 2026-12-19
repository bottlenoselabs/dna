// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace bottlenoselabs.Dna.Analyzers.DnaReadability0003;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ObjectArgumentCodeFixProvider))]
[Shared]
public sealed class ObjectArgumentCodeFixProvider : DocumentCodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => [ObjectArgumentAnalyzer.DiagnosticId];

    protected override string Title => "Put the object in a local variable first";

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        var expression = (ExpressionSyntax)root!.FindToken(context.Span.Start).Parent!;
        if (MovableObjects.FindStatement(expression, model!) is not null)
        {
            await base.RegisterCodeFixesAsync(context).ConfigureAwait(false);
        }
    }

    protected override async Task<Document> FixAsync(
        Document document,
        ImmutableArray<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var names = new Dictionary<SyntaxNode, HashSet<string>>();
        var changes = new List<TextChange>();
        foreach (var diagnostic in diagnostics)
        {
            var expression = (ExpressionSyntax)root!.FindToken(diagnostic.Location.SourceSpan.Start).Parent!;
            if (MovableObjects.FindStatement(expression, model!) is { } statement)
            {
                var name = GetName(expression, statement, model!, names);
                var indentation = SourceLines.GetIndentation(text, statement.SpanStart);
                var declaration = $"var {name} = {GetText(expression, text, indentation)};{SourceLines.GetLineBreak(text)}{indentation}";
                changes.Add(new TextChange(new TextSpan(statement.SpanStart, 0), declaration));
                changes.Add(new TextChange(expression.Span, name));
            }
        }

        return document.WithText(text.WithChanges(changes.OrderBy(change => change.Span.Start)));
    }

    private static string GetName(
        ExpressionSyntax expression,
        StatementSyntax statement,
        SemanticModel model,
        Dictionary<SyntaxNode, HashSet<string>> names)
    {
        var scope = statement.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax and not GlobalStatementSyntax) ?? statement.SyntaxTree.GetRoot();
        if (!names.TryGetValue(scope, out var usedNames))
        {
            usedNames = [.. scope.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken)).Select(token => token.ValueText)];
            names.Add(scope, usedNames);
        }

        var baseName = GetCamelCase(model.GetTypeInfo(expression).Type!.Name);
        var name = baseName;
        var number = 2;
        while (SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None || !usedNames.Add(name))
        {
            name = $"{baseName}{number}";
            number++;
        }

        return name;
    }

    private static string GetCamelCase(string name)
    {
        var length = name.TakeWhile(char.IsUpper).Count();
        var lowerLength = length > 1 && length < name.Length ? length - 1 : length;
        return string.Concat(name.Select((character, index) => index < lowerLength ? char.ToLowerInvariant(character) : character));
    }

    private static string GetText(
        ExpressionSyntax expression,
        SourceText text,
        string indentation)
    {
        var oldIndentation = SourceLines.GetIndentation(text, expression.SpanStart);
        var expressionText = text.ToString(expression.Span);
        return oldIndentation == indentation ? expressionText : expressionText.Replace("\n" + oldIndentation, "\n" + indentation);
    }
}
