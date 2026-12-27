// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Testing.Generators;

internal static class AssemblyFixtures
{
    public static ImmutableArray<string> Find(IAssemblySymbol assembly)
    {
        return
        [
            .. assembly.GetAttributes()
                .Where(static attribute => attribute.AttributeClass?.ToDisplayString() == "bottlenoselabs.Dna.Testing.AssemblyFixtureAttribute")
                .Select(static attribute => ((ITypeSymbol)attribute.ConstructorArguments[0].Value!).ToDisplayString())
        ];
    }

    public static string GetClassName(IAssemblySymbol assembly)
    {
        return assembly.Name.Replace('.', '_') + "_Fixtures";
    }
}
