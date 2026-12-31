// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0024;

internal sealed class EntityAccess(ImmutableArray<INamedTypeSymbol> entityTypes)
{
    public string? FindInFields(ITypeSymbol type)
    {
        return FindInFields(type, new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default));
    }

    public string? FindInOperation(IOperation operation)
    {
        if (operation.ConstantValue.HasValue)
        {
            return null;
        }

        var member = operation switch
        {
            IInvocationOperation invocation => invocation.TargetMethod,
            IMemberReferenceOperation reference => reference.Member,
            _ => null
        };
        return (Find(member?.ContainingType) ?? Find(operation.Type))?.Name;
    }

    private string? FindInFields(ITypeSymbol type, HashSet<ITypeSymbol> visited)
    {
        if (Find(type) is { } found)
        {
            return found.Name;
        }

        var arguments = type is INamedTypeSymbol named ? named.TypeArguments : [];
        var inArguments = arguments.Select(x => FindInFields(x, visited)).FirstOrDefault(static x => x != null);
        if (inArguments != null || !visited.Add(type.OriginalDefinition))
        {
            return inArguments;
        }

        foreach (var field in type.OriginalDefinition.GetMembers().OfType<IFieldSymbol>().Where(static x => !x.IsStatic))
        {
            var inField = Find(field.Type) != null
                ? $"{type.Name}.{GameCodeStaticFields.GetDeclared(field).Name}"
                : FindInFields(field.Type, visited);
            if (inField != null)
            {
                return inField;
            }
        }

        return null;
    }

    private INamedTypeSymbol? Find(ITypeSymbol? type)
    {
        return type switch
        {
            IPointerTypeSymbol pointer => Find(pointer.PointedAtType),
            IArrayTypeSymbol array => Find(array.ElementType),
            INamedTypeSymbol named when entityTypes.Contains(named, SymbolEqualityComparer.Default) => named,
            INamedTypeSymbol named => named.TypeArguments.Select(Find).FirstOrDefault(static x => x != null),
            _ => null
        };
    }
}
