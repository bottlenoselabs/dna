// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Analyzers;

internal static class GameCodeStaticFields
{
    public static IEnumerable<IFieldSymbol> Get(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol { IsStatic: true, IsConst: false } field)
            {
                yield return field;
            }
        }
    }

    public static ISymbol GetDeclared(IFieldSymbol field)
    {
        return field.AssociatedSymbol ?? field;
    }
}
