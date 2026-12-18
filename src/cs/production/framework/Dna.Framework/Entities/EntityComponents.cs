// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class EntityComponents
{
    private const int Unknown = 0;
    private const int TagSize = 1;
    private const int RelationshipCode = -1;

    private static EntityComponentSizes _sizes;
    private static EntityMask _dataMask;
    private static EntityMask _relationshipMask;
    private static int _count;

    public static int Count => Volatile.Read(ref _count);

    internal static ref readonly EntityMask DataMask => ref _dataMask;

    internal static ref readonly EntityMask RelationshipMask => ref _relationshipMask;

    internal static int Add()
    {
        var index = Interlocked.Increment(ref _count) - 1;
        if (index >= World.MaximumComponentCount)
        {
            _ = Interlocked.Decrement(ref _count);
            Checks.Fail("There can be at most {0} kinds of components and tags, and one more was used."u8, World.MaximumComponentCount);
            return -1;
        }

        return index;
    }

    internal static int GetSize(int index)
    {
        var encodedSize = _sizes[index];
        return encodedSize == RelationshipCode ? sizeof(Entity) : encodedSize - 1;
    }

    public static bool IsRelationship(int index)
    {
        return index >= 0 && index < World.MaximumComponentCount && _sizes[index] == RelationshipCode;
    }

    public static bool IsTag(int index)
    {
        return index >= 0 && index < World.MaximumComponentCount && _sizes[index] == TagSize;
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

    private static bool Check(
        int index,
        int encodedSize,
        ReadOnlySpan<byte> mismatch)
    {
        if (index < 0)
        {
            return false;
        }

        var found = Interlocked.CompareExchange(ref _sizes[index], encodedSize, Unknown);
        if (found == Unknown)
        {
            if (encodedSize == RelationshipCode)
            {
                _relationshipMask.AddAtomically(index);
            }

            if (encodedSize != TagSize)
            {
                _dataMask.AddAtomically(index);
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
