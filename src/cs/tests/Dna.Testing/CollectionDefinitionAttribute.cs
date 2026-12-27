// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Testing;

[AttributeUsage(AttributeTargets.Class)]
public sealed class CollectionDefinitionAttribute(string name) : Attribute
{
    public string Name { get; } = name;

    public bool DisableParallelization { get; set; }
}
