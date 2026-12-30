// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class QueueBoundedInline
{
    extension<T, TItems>(ref QueueBoundedInline<T, TItems> queue)
        where T : unmanaged
        where TItems : unmanaged
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Enqueue(in T item)
        {
            if (queue.IsFull)
            {
                Checks.Fail("A QueueBoundedInline of {0} items is full, so an item wasn't enqueued."u8, queue.Capacity);
                return false;
            }

            queue.Room[queue.GetSlot(queue.Count)] = item;
            queue.Count++;
            return true;
        }

        [EndsRef]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dequeue()
        {
            if (queue.IsEmpty)
            {
                Checks.Fail("An empty QueueBoundedInline was dequeued from."u8);
                return default;
            }

            var item = queue.Room[queue.Head];
            queue.Head = queue.GetSlot(1);
            queue.Count--;
            return item;
        }

        [EndsRef]
        public void Clear()
        {
            queue.Head = 0;
            queue.Count = 0;
        }
    }
}
