// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IEntityTypeDescriber<T>
    where T : unmanaged
{
    ReadOnlySpan<byte> Name { get; }

    ulong NameHash { get; }

    ulong LayoutKey { get; }

    ulong LayoutHash { get; }

    bool IsState { get; }

    int StateSizeBytes { get; }

    ReadOnlySpan<int> StateRanges { get; }

    ReadOnlySpan<int> SavedRanges { get; }

    void Inspect(
        ref T value,
        EntityFields fields);
}
