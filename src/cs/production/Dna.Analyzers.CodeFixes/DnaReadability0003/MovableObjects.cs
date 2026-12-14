// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace bottlenoselabs.Dna.Analyzers.DnaReadability0003;

internal static class MovableObjects
{
    public static StatementSyntax? FindStatement(
        ExpressionSyntax expression,
        SemanticModel model)
    {
        if (expression is ImplicitObjectCreationExpressionSyntax || ChangesVariables(expression, model) || HasTextOnSeveralLines(expression))
        {
            return null;
        }

        SyntaxNode node = expression;
        while (node.Parent is { } parent and not StatementSyntax)
        {
            if (!IsEvaluatedFirst(node, parent, model))
            {
                return null;
            }

            node = parent;
        }

        return node.Parent is StatementSyntax statement && CanHaveLocalBefore(statement) ? statement : null;
    }

    private static bool CanHaveLocalBefore(StatementSyntax statement)
    {
        return statement is ExpressionStatementSyntax or LocalDeclarationStatementSyntax or ReturnStatementSyntax &&
               statement.Parent is BlockSyntax or SwitchSectionSyntax or GlobalStatementSyntax &&
               string.IsNullOrWhiteSpace(GetLineBefore(statement));
    }

    private static string GetLineBefore(StatementSyntax statement)
    {
        var text = statement.SyntaxTree.GetText();
        var line = text.Lines.GetLineFromPosition(statement.SpanStart);
        return text.ToString(line.Span).Substring(0, statement.SpanStart - line.Start);
    }

    private static bool IsEvaluatedFirst(
        SyntaxNode node,
        SyntaxNode parent,
        SemanticModel model)
    {
        return parent switch
        {
            ArgumentSyntax or ParenthesizedExpressionSyntax or CastExpressionSyntax or EqualsValueClauseSyntax or VariableDeclaratorSyntax => true,
            VariableDeclarationSyntax declaration => declaration.Variables[0] == node,
            BaseArgumentListSyntax list => list.Arguments.TakeWhile(argument => argument != node).All(argument => IsUnaffected(argument.Expression, model)),
            InvocationExpressionSyntax invocation => invocation.Expression == node || IsUnaffected(invocation.Expression, model),
            ElementAccessExpressionSyntax access => access.Expression == node || IsUnaffected(access.Expression, model),
            BaseObjectCreationExpressionSyntax creation => creation.ArgumentList == node,
            MemberAccessExpressionSyntax => true,
            AssignmentExpressionSyntax assignment => assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && assignment.Right == node && IsUnaffected(assignment.Left, model),
            _ => false
        };
    }

    private static bool IsUnaffected(
        ExpressionSyntax expression,
        SemanticModel model)
    {
        if (expression is ThisExpressionSyntax or BaseExpressionSyntax or PredefinedTypeSyntax || model.GetConstantValue(expression).HasValue)
        {
            return true;
        }

        var isUnaffected = model.GetSymbolInfo(expression).Symbol switch
        {
            ILocalSymbol or IParameterSymbol or IMethodSymbol or INamespaceOrTypeSymbol or IDiscardSymbol => true,
            IFieldSymbol field => field.IsReadOnly,
            _ => false
        };
        return isUnaffected && expression switch
        {
            MemberAccessExpressionSyntax access => IsUnaffected(access.Expression, model),
            NameSyntax => true,
            _ => false
        };
    }

    private static bool ChangesVariables(
        ExpressionSyntax expression,
        SemanticModel model)
    {
        return expression.DescendantNodes().Any(node => node switch
        {
            AssignmentExpressionSyntax assignment => assignment.Parent is not InitializerExpressionSyntax,
            PrefixUnaryExpressionSyntax unary => unary.IsKind(SyntaxKind.PreIncrementExpression) || unary.IsKind(SyntaxKind.PreDecrementExpression),
            PostfixUnaryExpressionSyntax unary => unary.IsKind(SyntaxKind.PostIncrementExpression) || unary.IsKind(SyntaxKind.PostDecrementExpression),
            ArgumentSyntax argument => argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword),
            InvocationExpressionSyntax invocation => !KeepsItsReceiver(model.GetSymbolInfo(invocation).Symbol as IMethodSymbol),
            _ => false
        });
    }

    private static bool KeepsItsReceiver(IMethodSymbol? method)
    {
        return method switch
        {
            { MethodKind: MethodKind.Ordinary } => method.IsStatic || method.IsReadOnly || method.ContainingType is { IsReferenceType: true } or { IsReadOnly: true },
            { MethodKind: MethodKind.ReducedExtension, ReducedFrom: { } extension } => extension.Parameters[0].RefKind != RefKind.Ref,
            _ => false
        };
    }

    private static bool HasTextOnSeveralLines(ExpressionSyntax expression)
    {
        var lines = expression.SyntaxTree.GetText().Lines;
        return expression.DescendantTokens().Any(token => lines.GetLinePosition(token.SpanStart).Line != lines.GetLinePosition(token.Span.End).Line) ||
               expression.DescendantNodes().OfType<InterpolatedStringExpressionSyntax>().Any();
    }
}
