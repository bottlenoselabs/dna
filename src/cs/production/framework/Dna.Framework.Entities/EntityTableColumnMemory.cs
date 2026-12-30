// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityTableColumnMemory
{
    private const int LargestAllocatedBytes = 1 << 16;

    public MemoryBlock Block;

    private readonly bool IsOnStack => !Block.IsEmpty && Block.AllocatorId == 0;

    private readonly MemoryStackArray* StackArray => (MemoryStackArray*)Block.Address - 1;

    [EndsRef]
    public bool Grow(
        MemoryAllocator allocator,
        long neededBytes)
    {
        if (neededBytes > int.MaxValue)
        {
            return false;
        }

        var sizeBytes = (int)neededBytes;
        if (IsOnStack)
        {
            return GrowOnStack(sizeBytes);
        }

        if (sizeBytes > LargestAllocatedBytes && !TargetPlatform.IsBrowser)
        {
            return MoveToStack(allocator, sizeBytes);
        }

        var grown = allocator.Reallocate(Block, sizeBytes);
        if (grown.IsEmpty)
        {
            return false;
        }

        Block = grown;
        return true;
    }

    public void Free(MemoryAllocator allocator)
    {
        if (IsOnStack)
        {
            unsafe
            {
                MemoryStackFunctions.Destroy(StackArray->Stack);
            }
        }
        else
        {
            allocator.Free(Block);
        }

        Block = default;
    }

    private bool GrowOnStack(int sizeBytes)
    {
        var array = StackArray;
        if (!MemoryStackFunctions.GrowArray(array, sizeBytes))
        {
            return false;
        }

        SetBlock(array, sizeBytes);
        return true;
    }

    private bool MoveToStack(
        MemoryAllocator allocator,
        int sizeBytes)
    {
        var stack = MemoryStack.Create(allocator);
        if (!stack.IsAlive)
        {
            return false;
        }

        var array = stack.AddArray(sizeof(byte), sizeBytes, default);
        if (array == null)
        {
            stack.Destroy();
            return false;
        }

        var before = Block;
        SetBlock(array, sizeBytes);
        before.Bytes.CopyTo(Block.Bytes);
        allocator.Free(before);
        return true;
    }

    private void SetBlock(
        MemoryStackArray* array,
        int sizeBytes)
    {
        unsafe
        {
            array->Count = sizeBytes;
            Block = new MemoryBlock((byte*)(array + 1), sizeBytes, 0);
        }
    }
}
