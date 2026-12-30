// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Analyzers;

internal static class BedrockAssemblies
{
    private const string Name = "bottlenoselabs.Dna.Framework.Bedrock";

    public static bool Contains(IAssemblySymbol? assembly)
    {
        return assembly != null && (assembly.Name == Name || assembly.Name.StartsWith(Name + ".", StringComparison.Ordinal));
    }

    public static bool IsTest(IAssemblySymbol assembly)
    {
        return assembly.Name.EndsWith(".Tests", StringComparison.Ordinal);
    }
}
