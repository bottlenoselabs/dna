// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal readonly struct Item(
    ulong key,
    ulong value)
{
    public ulong Key { get; } = key;

    public ulong Value { get; } = value;
}
