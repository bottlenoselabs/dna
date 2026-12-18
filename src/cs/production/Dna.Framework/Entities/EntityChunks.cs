// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityChunks
{
    private readonly ulong _mask;

    internal EntityChunks(ulong mask)
    {
        _mask = mask;
    }

    public EntityChunkIterator GetEnumerator()
    {
        return new EntityChunkIterator(_mask);
    }
}
