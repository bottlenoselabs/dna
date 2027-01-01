// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly record struct EntityRow
{
    private readonly int _index;

    internal EntityRow(int index)
    {
        _index = index;
    }

    public static implicit operator int(EntityRow row)
    {
        return row._index;
    }

    public int ToInt32()
    {
        return _index;
    }
}
