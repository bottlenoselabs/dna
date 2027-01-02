// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal readonly struct MemorySnapshotBlockKey(long id, long generation) : IHashKey<MemorySnapshotBlockKey>
{
    private const int GenerationShift = 32;

    private readonly long _id = id;
    private readonly long _generation = generation;

    static bool IHashKey<MemorySnapshotBlockKey>.AreEqual(in MemorySnapshotBlockKey left, in MemorySnapshotBlockKey right)
    {
        return left._id == right._id && left._generation == right._generation;
    }

    static ulong IHashKey<MemorySnapshotBlockKey>.GetHash(in MemorySnapshotBlockKey key)
    {
        return (ulong)(key._id ^ (key._generation << GenerationShift));
    }
}
