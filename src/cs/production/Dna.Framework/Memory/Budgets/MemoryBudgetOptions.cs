// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryBudgetOptions(
    in StringName name,
    long size)
{
    public StringName Name { get; } = name;

    public long Size { get; } = size;
}
