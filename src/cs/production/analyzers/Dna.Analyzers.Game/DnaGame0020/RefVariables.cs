// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0020;

internal static class RefVariables
{
    public static object? GetAssigned(IOperation operation)
    {
        return operation switch
        {
            IFlowCaptureOperation capture => capture.Id,
            ISimpleAssignmentOperation { Target: ILocalReferenceOperation { Local: var local } } assignment when assignment.IsRef || !local.IsRef => local,
            IArgumentOperation argument => GetGivenBack(argument),
            _ => null
        };
    }

    public static object? GetFilled(IOperation operation)
    {
        if (operation is not ISimpleAssignmentOperation { Target: IMemberReferenceOperation { Instance: { Type.IsRefLikeType: true } owner } member } assignment)
        {
            return null;
        }

        var isRef = assignment.IsRef || member.Type is { IsRefLikeType: true };
        return isRef ? GetVariable(owner) : null;
    }

    public static object? GetUsed(IOperation operation)
    {
        var variable = GetVariable(operation);
        var isRefStruct = operation.Type is { IsRefLikeType: true };
        var isUsed = operation.Parent switch
        {
            IAssignmentOperation assignment when assignment.Target == operation => GetAssigned(assignment) == null,
            IPropertyReferenceOperation { Property.Name: "Length" or "IsEmpty" } when isRefStruct => false,
            IArgumentOperation { Parameter.RefKind: RefKind.Out } or IDeclarationExpressionOperation => false,
            IArgumentOperation { Parameter.RefKind: not RefKind.None } or IInvocationOperation => true,
            _ => variable is not CaptureId || isRefStruct
        };
        return isUsed ? variable : null;
    }

    public static bool IsWaitingOperand(IOperation operand)
    {
        return operand switch
        {
            IArgumentOperation argument => RefSymbols.IsGivenByRef(argument.Parameter),
            { Parent: IAssignmentOperation assignment } => GetAssigned(assignment) == null,
            _ => operand.Parent is IInvocationOperation or IPropertyReferenceOperation or IImplicitIndexerReferenceOperation
        };
    }

    private static object? GetGivenBack(IArgumentOperation argument)
    {
        if (argument.Parameter is not { RefKind: RefKind.Out, Type.IsRefLikeType: true })
        {
            return null;
        }

        var given = argument.Value is IDeclarationExpressionOperation declared ? declared.Expression : argument.Value;
        return GetVariable(given);
    }

    private static object? GetVariable(IOperation operation)
    {
        return operation switch
        {
            ILocalReferenceOperation { Local: var local } when local.IsRef || local.Type.IsRefLikeType => local,
            IParameterReferenceOperation parameter => parameter.Parameter,
            IInstanceReferenceOperation => operation.Type?.OriginalDefinition,
            IFlowCaptureReferenceOperation capture => capture.Id,
            _ => null
        };
    }
}
