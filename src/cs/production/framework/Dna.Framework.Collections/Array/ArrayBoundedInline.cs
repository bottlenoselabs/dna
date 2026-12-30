// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class ArrayBoundedInline
{
    extension<T, TItems>(ref ArrayBoundedInline<T, TItems> items)
        where T : unmanaged
        where TItems : unmanaged
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Add(in T item)
        {
            if (items.Count == items.Capacity)
            {
                Checks.Fail("An ArrayBoundedInline of {0} items is full, so an item wasn't added."u8, items.Capacity);
                return false;
            }

            items.Room[items.Count] = item;
            items.Count++;
            return true;
        }

        [EndsRef]
        public void RemoveAt(int index)
        {
            var span = items.AsSpan();
            if (ArrayFunctions.CheckIndex(index, span.Length))
            {
                span[(index + 1)..].CopyTo(span[index..]);
                items.Count--;
            }
        }

        [EndsRef]
        public void Clear()
        {
            items.Count = 0;
        }
    }
}
