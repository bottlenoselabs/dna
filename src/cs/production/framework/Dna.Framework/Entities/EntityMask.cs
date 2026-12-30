// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal struct EntityMask
{
    private EntityMaskWords _words;

    public readonly bool IsEmpty
    {
        get
        {
            for (var word = 0; word < EntityMaskWords.Count; word++)
            {
                if (_words[word] != 0)
                {
                    return false;
                }
            }

            return true;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly bool Has(int index)
    {
        return (_words[index >> 6] & (1UL << index)) != 0;
    }

    public void Add(int index)
    {
        _words[index >> 6] |= 1UL << index;
    }

    public void AddAtomically(int index)
    {
        ref var word = ref _words[index >> 6];
        var bit = 1UL << index;
        var found = Volatile.Read(ref word);
        while (true)
        {
            var before = Interlocked.CompareExchange(ref word, found | bit, found);
            if (before == found)
            {
                return;
            }

            found = before;
        }
    }

    public void AddAll(in EntityMask other)
    {
        for (var word = 0; word < EntityMaskWords.Count; word++)
        {
            _words[word] |= other._words[word];
        }
    }

    public void Remove(int index)
    {
        _words[index >> 6] &= ~(1UL << index);
    }

    public readonly bool IsSameAs(in EntityMask other)
    {
        for (var word = 0; word < EntityMaskWords.Count; word++)
        {
            if (_words[word] != other._words[word])
            {
                return false;
            }
        }

        return true;
    }

    public readonly bool HasAll(in EntityMask other)
    {
        for (var word = 0; word < EntityMaskWords.Count; word++)
        {
            if ((_words[word] & other._words[word]) != other._words[word])
            {
                return false;
            }
        }

        return true;
    }

    public readonly bool HasAny(in EntityMask other)
    {
        for (var word = 0; word < EntityMaskWords.Count; word++)
        {
            if ((_words[word] & other._words[word]) != 0)
            {
                return true;
            }
        }

        return false;
    }

    public readonly int CountShared(in EntityMask other)
    {
        var count = 0;
        for (var word = 0; word < EntityMaskWords.Count; word++)
        {
            count += BitOperations.PopCount(_words[word] & other._words[word]);
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly int CountSharedBelow(
        in EntityMask other,
        int index)
    {
        var count = 0;
        var last = index >> 6;
        for (var word = 0; word < last; word++)
        {
            count += BitOperations.PopCount(_words[word] & other._words[word]);
        }

        var below = (1UL << index) - 1;
        return count + BitOperations.PopCount(_words[last] & other._words[last] & below);
    }

    public readonly int FindShared(
        in EntityMask other,
        int first)
    {
        for (var word = first >> 6; word < EntityMaskWords.Count; word++)
        {
            var shared = _words[word] & other._words[word];
            if (word == first >> 6)
            {
                shared &= ~((1UL << first) - 1);
            }

            if (shared != 0)
            {
                return (word << 6) + BitOperations.TrailingZeroCount(shared);
            }
        }

        return -1;
    }
}
