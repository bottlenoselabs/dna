// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class WorldList
{
    private static WorldListState* _state;

    public static int Count => Volatile.Read(ref State.Count);

    private static ref WorldListState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = Memory.GetSharedState<WorldListState>("WorldList"u8, out _);
                }

                return ref *_state;
            }
        }
    }

    internal static bool TryGetIndex(Entity entity, out int index)
    {
        ref var state = ref State;
        state.Lock.Enter();
        index = 0;
        var isFound = false;
        unsafe
        {
            for (var world = state.First; world != null; world = world->Next)
            {
                isFound = world->Contains(entity);
                if (isFound)
                {
                    break;
                }

                index++;
            }
        }

        state.Lock.Exit();
        return isFound;
    }

    internal static void Add(WorldState* world)
    {
        ref var state = ref State;
        state.Lock.Enter();
        unsafe
        {
            world->Previous = state.Last;
            world->Next = null;
            if (state.Last != null)
            {
                state.Last->Next = world;
            }
            else
            {
                state.First = world;
            }
        }

        state.Last = world;
        state.Count++;
        state.Lock.Exit();
    }

    internal static void Remove(WorldState* world)
    {
        ref var state = ref State;
        state.Lock.Enter();
        unsafe
        {
            if (world->Previous != null)
            {
                world->Previous->Next = world->Next;
            }
            else
            {
                state.First = world->Next;
            }

            if (world->Next != null)
            {
                world->Next->Previous = world->Previous;
            }
            else
            {
                state.Last = world->Previous;
            }

            world->Previous = null;
            world->Next = null;
        }

        state.Count--;
        state.Lock.Exit();
    }

    internal static void ReplaceSystems()
    {
        ref var state = ref State;
        state.Lock.Enter();
        unsafe
        {
            for (var world = state.First; world != null; world = world->Next)
            {
                world->ReplaceSystems();
            }
        }

        state.Lock.Exit();
    }

    public static int Read(Span<World> destination)
    {
        ref var state = ref State;
        state.Lock.Enter();
        var count = 0;
        unsafe
        {
            for (var world = state.First; world != null && count < destination.Length; world = world->Next)
            {
                destination[count++] = new World(world->Allocator, world);
            }
        }

        state.Lock.Exit();
        return count;
    }
}
