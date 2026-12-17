// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public ref struct DequeIterator<T>
    where T : unmanaged
{
    private readonly Span<T> _first;
    private readonly Span<T> _second;
    private int _index;

    internal DequeIterator(Span<T> first, Span<T> second)
    {
        _first = first;
        _second = second;
        _index = -1;
    }

    public readonly ref T Current => ref _index < _first.Length ? ref _first[_index] : ref _second[_index - _first.Length];

    public bool MoveNext()
    {
        return ++_index < _first.Length + _second.Length;
    }
}
