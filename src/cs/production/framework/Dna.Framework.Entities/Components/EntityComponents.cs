// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class EntityComponents
{
    private const int Unknown = 0;
    internal const int TagSize = 1;
    internal const int RelationshipCode = -1;

    private static EntityComponentsState* _state;

    public static int Count => Volatile.Read(ref State.Count);

    internal static ref readonly EntityMask DataMask => ref State.DataMask;

    internal static ref readonly EntityMask RelationshipMask => ref State.RelationshipMask;

    private static ref EntityComponentsState State
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = FindState();
                }

                return ref *_state;
            }
        }
    }

    internal static void Forget()
    {
        _state = null;
    }

    internal static int GetIndex<T>()
        where T : unmanaged
    {
        return EntityComponentIndex<T>.Value;
    }

    internal static int FindOrAdd(ulong nameHash, int usedIndex)
    {
        ref var state = ref State;
        ReadOnlySpan<ulong> nameHashes = state.NameHashes;
        var found = nameHashes[..Count].IndexOf(nameHash);
        if (found >= 0)
        {
            return found;
        }

        var isUsedWithoutName = usedIndex >= 0 && usedIndex < Count && state.NameHashes[usedIndex] == 0;
        var index = isUsedWithoutName ? usedIndex : Add();
        if (index >= 0)
        {
            state.NameHashes[index] = nameHash;
        }

        return index;
    }

    internal static ulong GetNameHash(int index)
    {
        return State.NameHashes[index];
    }

    internal static int Find(ulong nameHash)
    {
        ReadOnlySpan<ulong> nameHashes = State.NameHashes;
        return nameHash == 0 ? -1 : nameHashes[..Count].IndexOf(nameHash);
    }

    internal static int Add()
    {
        ref var state = ref State;
        var index = Interlocked.Increment(ref state.Count) - 1;
        if (index >= World.MaximumComponentCount)
        {
            _ = Interlocked.Decrement(ref state.Count);
            Checks.Fail("There can be at most {0} kinds of components and tags, and one more was used."u8, World.MaximumComponentCount);
            return -1;
        }

        return index;
    }

    internal static int GetSize(int index)
    {
        var encodedSize = State.Sizes[index];
        return encodedSize == RelationshipCode ? sizeof(Entity) : encodedSize - 1;
    }

    internal static int GetEncodedSize(int size)
    {
        return size + TagSize;
    }

    internal static void SetKind(int index, int encodedSize)
    {
        _ = encodedSize switch
        {
            Unknown => true,
            TagSize => CheckTag(index),
            RelationshipCode => CheckRelationship(index),
            _ => CheckData(index, encodedSize - TagSize)
        };
    }

    internal static bool IsOtherKind(int index, int encodedSize)
    {
        var found = State.Sizes[index];
        return found != Unknown && encodedSize != Unknown && found != encodedSize;
    }

    internal static bool IsData(
        int index,
        int size)
    {
        return State.Sizes[index] == size + TagSize;
    }

    public static bool IsRelationship(int index)
    {
        return index >= 0 && index < World.MaximumComponentCount && State.Sizes[index] == RelationshipCode;
    }

    public static bool IsTag(int index)
    {
        return index >= 0 && index < World.MaximumComponentCount && State.Sizes[index] == TagSize;
    }

    internal static bool CheckData(
        int index,
        int size)
    {
        return Check(index, size + TagSize, "A tag or a relationship was set or read as if it were a component: add it instead."u8);
    }

    internal static bool CheckTag(int index)
    {
        return Check(index, TagSize, "A component or a relationship was added without a value or a target, as if it were a tag."u8);
    }

    internal static bool CheckRelationship(int index)
    {
        return Check(index, RelationshipCode, "A component or a tag was added with a target, as if it were a relationship."u8);
    }

    private static EntityComponentsState* FindState()
    {
        return Memory.GetSharedState<EntityComponentsState>("EntityComponents"u8, out _);
    }

    private static bool Check(
        int index,
        int encodedSize,
        ReadOnlySpan<byte> mismatch)
    {
        ref var state = ref State;
        if (index < 0)
        {
            return false;
        }

        if (Volatile.Read(ref state.Sizes[index]) == encodedSize)
        {
            return true;
        }

        var found = Interlocked.CompareExchange(ref state.Sizes[index], encodedSize, Unknown);
        if (found == Unknown)
        {
            if (encodedSize == RelationshipCode)
            {
                state.RelationshipMask.AddAtomically(index);
            }

            if (encodedSize != TagSize)
            {
                state.DataMask.AddAtomically(index);
            }

            return true;
        }

        if (found != encodedSize)
        {
            Checks.Fail(mismatch);
            return false;
        }

        return true;
    }
}
