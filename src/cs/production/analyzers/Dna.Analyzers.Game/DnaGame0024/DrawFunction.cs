// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0024;

internal sealed class DrawFunction
{
    public DrawFunction(ImmutableArray<IOperation> blocks, EntityAccess access)
    {
        var operations = blocks.SelectMany(static x => x.DescendantsAndSelf()).ToList();
        Calls = [.. operations.SelectMany(GetCalled).Select(static x => x.OriginalDefinition)];
        FirstUse = operations
            .Where(x => access.FindInOperation(x) != null)
            .OrderBy(static x => x.Syntax.SpanStart)
            .FirstOrDefault();
        UsedName = FirstUse == null ? null : access.FindInOperation(FirstUse);
    }

    public ImmutableArray<IMethodSymbol> Calls { get; }

    public IOperation? FirstUse { get; }

    public string? UsedName { get; }

    private static IEnumerable<IMethodSymbol> GetCalled(IOperation operation)
    {
        IEnumerable<IMethodSymbol?> called = operation switch
        {
            IInvocationOperation invocation => [invocation.TargetMethod],
            IMethodReferenceOperation reference => [reference.Method],
            IObjectCreationOperation creation => [creation.Constructor],
            IPropertyReferenceOperation reference => GetAccessors(reference),
            _ => []
        };
        return called.OfType<IMethodSymbol>();
    }

    private static IEnumerable<IMethodSymbol?> GetAccessors(IPropertyReferenceOperation reference)
    {
        var isTarget = reference.Parent is IAssignmentOperation assignment && assignment.Target == reference;
        var isWritten = isTarget || reference.Parent is IIncrementOrDecrementOperation;
        var isRead = !isTarget || reference.Parent is not ISimpleAssignmentOperation;
        return [isRead ? reference.Property.GetMethod : null, isWritten ? reference.Property.SetMethod : null];
    }
}
