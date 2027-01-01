// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Analyzers;

internal static class TestMethods
{
    public static bool IsTest(ISymbol method)
    {
        return method.GetAttributes().Any(attribute => IsTestAttribute(attribute.AttributeClass));
    }

    private static bool IsTestAttribute(INamedTypeSymbol? type)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            if (current.ToDisplayString() is "Xunit.FactAttribute" or "bottlenoselabs.Dna.Testing.FactAttribute" or "bottlenoselabs.Dna.Testing.TheoryAttribute")
            {
                return true;
            }
        }

        return false;
    }
}
