// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class EntityComponents
{
    private const int Unknown = 0;
    private const int TagSize = 1;

    private static EntityComponentSizes _sizes;
    private static EntityMask _dataMask;
    private static int _count;

    public static int Count => Volatile.Read(ref _count);

    public static ref readonly EntityMask DataMask => ref _dataMask;

    public static int Add()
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

    public static int GetSize(int index)
    {
        return _sizes[index] - 1;
    }

    public static bool CheckData(
        int index,
        int size)
    {
        return Check(index, size + TagSize, "A tag was set with a value, as if it were a component: add it instead."u8);
    }

    public static bool CheckTag(int index)
    {
        return Check(index, TagSize, "A component was added without a value, as if it were a tag: set it instead."u8);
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
