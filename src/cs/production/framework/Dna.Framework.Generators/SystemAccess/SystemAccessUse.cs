// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Framework.Generators;

internal static class SystemAccessUse
{
    public static bool IsRead(IOperation found)
    {
        var used = found;
        while (used.Parent is { } parent && IsPartOf(parent, used))
        {
            if (parent is IConversionOperation conversion && IsReadOnlySpan(conversion.Type))
            {
                return true;
            }

            used = parent;
        }

        return IsReadBy(used.Parent, used);
    }

    private static bool IsPartOf(IOperation parent, IOperation used)
    {
        return parent switch
        {
            IConversionOperation conversion => conversion.GetConversion().IsIdentity || IsSpan(conversion.Type) || IsReadOnlySpan(conversion.Type),
            IFieldReferenceOperation => true,
            IInlineArrayAccessOperation access => access.Instance == used,
            IPropertyReferenceOperation property => property.Instance == used && IsReadOnlyGetter(property.Property),
            IInvalidOperation => parent.Syntax is ElementAccessExpressionSyntax,
            _ => false
        };
    }

    private static bool IsReadBy(IOperation? parent, IOperation used)
    {
        if (parent is IForEachLoopOperation loop)
        {
            var isOfLanguage = IsSpan(used.Type) || IsReadOnlySpan(used.Type) || SystemAccessTypes.IsArrayFixed(used.Type);
            return isOfLanguage && loop.LoopControlVariable is IVariableDeclaratorOperation { Symbol.RefKind: RefKind.None or RefKind.RefReadOnly };
        }

        if (used.Type == null || (used.Type.IsRefLikeType && !IsReadOnlySpan(used.Type)))
        {
            return false;
        }

        return parent switch
        {
            IArgumentOperation argument => argument.Parameter?.RefKind is RefKind.None or RefKind.In or RefKind.RefReadOnlyParameter,
            IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declarator } => declarator.Symbol.RefKind is RefKind.None or RefKind.In,
            ISimpleAssignmentOperation assignment => assignment.Value == used && !assignment.IsRef,
            ICompoundAssignmentOperation assignment => assignment.Value == used,
            IInvocationOperation invocation => invocation.Instance == used && !GivesItsItems(invocation.TargetMethod) && (invocation.TargetMethod.IsReadOnly || invocation.TargetMethod.ContainingType.IsReadOnly || invocation.TargetMethod.ContainingType.SpecialType != SpecialType.None),
            IReturnOperation => !IsReturnedByRef(used.Syntax),
            IConditionalOperation conditional => conditional.Condition == used || !conditional.IsRef,
            IConversionOperation or IBinaryOperation or IUnaryOperation or IIsPatternOperation or ISwitchOperation or ISwitchExpressionOperation or ISwitchExpressionArmOperation => true,
            _ => false
        };
    }

    private static bool GivesItsItems(IMethodSymbol method)
    {
        return (method.ReturnsByRef || IsSpan(method.ReturnType)) && !SystemAccessTypes.IsEntityType(method.ContainingType) && !SystemAccessTypes.IsBelowEntities(method.ContainingAssembly);
    }

    private static bool IsReturnedByRef(SyntaxNode syntax)
    {
        var parent = syntax.Parent;
        while (parent is ParenthesizedExpressionSyntax)
        {
            parent = parent.Parent;
        }

        return parent is RefExpressionSyntax;
    }

    private static bool IsReadOnlyGetter(IPropertySymbol property)
    {
        return IsSpan(property.ContainingType) || IsReadOnlySpan(property.ContainingType) || property.ContainingType.IsReadOnly || property.GetMethod is { IsReadOnly: true };
    }

    private static bool IsSpan(ITypeSymbol? type)
    {
        return type is { Name: "Span" } && type.ContainingNamespace?.ToDisplayString() == "System";
    }

    private static bool IsReadOnlySpan(ITypeSymbol? type)
    {
        return type is { Name: "ReadOnlySpan" } && type.ContainingNamespace?.ToDisplayString() == "System";
    }
}
