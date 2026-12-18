// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class WorldList
{
    private static MemoryLock _lock;
    private static WorldState* _first;
    private static WorldState* _last;
    private static int _count;

    public static int Count => Volatile.Read(ref _count);

    internal static void Add(WorldState* world)
    {
        _lock.Enter();
        unsafe
        {
            world->Previous = _last;
            world->Next = null;
            if (_last != null)
            {
                _last->Next = world;
            }
            else
            {
                _first = world;
            }
        }

        _last = world;
        _count++;
        _lock.Exit();
    }

    internal static void Remove(WorldState* world)
    {
        _lock.Enter();
        unsafe
        {
            if (world->Previous != null)
            {
                world->Previous->Next = world->Next;
            }
            else
            {
                _first = world->Next;
            }

            if (world->Next != null)
            {
                world->Next->Previous = world->Previous;
            }
            else
            {
                _last = world->Previous;
            }

            world->Previous = null;
            world->Next = null;
        }

        _count--;
        _lock.Exit();
    }

    public static int Read(Span<World> destination)
    {
        _lock.Enter();
        var count = 0;
        unsafe
        {
            for (var world = _first; world != null && count < destination.Length; world = world->Next)
            {
                destination[count++] = new World(world->Allocator, world);
            }
        }

        _lock.Exit();
        return count;
    }
}
