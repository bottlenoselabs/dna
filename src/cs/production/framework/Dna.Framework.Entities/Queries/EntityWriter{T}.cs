// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct EntityWriter<T>
    where T : unmanaged
{
    private readonly Span<T> _items;
    private readonly int _start;

    internal EntityWriter(Span<T> items, int start)
    {
        _items = items;
        _start = start;
    }

    public ref T Get(EntityRow row)
    {
        return ref _items[row - _start];
    }
}
