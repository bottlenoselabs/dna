// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AttributeUsage(AttributeTargets.Struct, Inherited = false)]
public sealed class ArrayFixedAttribute<T>(int length) : Attribute
{
    public int Length { get; } = length;
}
