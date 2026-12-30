// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework.Generators;

internal sealed record ArrayFixedItems(ITypeSymbol Type, int Length)
{
    private const string AttributeName = "bottlenoselabs.Dna.Framework.ArrayFixedAttribute<T>";

    public static ArrayFixedItems? Get(INamedTypeSymbol type)
    {
        var attribute = type.GetAttributes().FirstOrDefault(static x => x.AttributeClass?.OriginalDefinition.ToDisplayString() == AttributeName);
        if (attribute == null
            || attribute.ConstructorArguments.Length != 1
            || attribute.ConstructorArguments[0].Value is not int length)
        {
            return null;
        }

        return new ArrayFixedItems(attribute.AttributeClass!.TypeArguments[0], length);
    }
}
