// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct EntityRowIterator
{
    private readonly int _end;
    private int _index;

    internal EntityRowIterator(int start, int end)
    {
        _index = start - 1;
        _end = end;
    }

    public readonly EntityRow Current => new(_index);

    public bool MoveNext()
    {
        return ++_index < _end;
    }
}
