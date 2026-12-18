// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct EntityChunkIterator
{
    private readonly ulong _mask;
    private int _table;

    internal EntityChunkIterator(ulong mask)
    {
        _mask = mask;
        _table = -1;
    }

    public readonly EntityChunk Current => new(_table);

    public bool MoveNext()
    {
        _table = Entities.FindTable(_mask, _table + 1);
        return _table >= 0;
    }
}
