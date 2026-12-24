// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace bottlenoselabs.Dna.Analyzers;

internal static class ObjectInitializers
{
    public static readonly SyntaxKind[] ExpressionKinds =
    [
        SyntaxKind.ObjectCreationExpression,
        SyntaxKind.ImplicitObjectCreationExpression,
        SyntaxKind.WithExpression
    ];

    private const int MinimumMemberCount = 2;

    public static InitializerExpressionSyntax? GetWithSeveralMembers(SyntaxNode expression)
    {
        var initializer = expression switch
        {
            BaseObjectCreationExpressionSyntax creation => creation.Initializer,
            WithExpressionSyntax with => with.Initializer,
            _ => null
        };
        return initializer is not null && initializer.Expressions.Count >= MinimumMemberCount && initializer.Expressions.All(IsMember) ? initializer : null;
    }

    public static Location GetLocation(SyntaxNode expression)
    {
        var span = expression switch
        {
            ObjectCreationExpressionSyntax creation => TextSpan.FromBounds(creation.SpanStart, creation.Type.Span.End),
            ImplicitObjectCreationExpressionSyntax creation => creation.NewKeyword.Span,
            WithExpressionSyntax with => with.WithKeyword.Span,
            _ => expression.Span
        };
        return Location.Create(expression.SyntaxTree, span);
    }

    private static bool IsMember(ExpressionSyntax expression)
    {
        return expression is AssignmentExpressionSyntax { Left: IdentifierNameSyntax };
    }
}
