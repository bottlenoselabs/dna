// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct EntityCommandPlace(int list, int offset)
{
    private readonly int _list = list;
    private readonly int _offset = offset;

    public bool IsAfter(EntityCommandPlace other)
    {
        return _list > other._list || (_list == other._list && _offset > other._offset);
    }
}
