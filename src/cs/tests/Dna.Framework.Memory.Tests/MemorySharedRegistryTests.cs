// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
public sealed class MemorySharedRegistryTests
{
    [Fact]
    public void WhenTheSharedRegistryIsRead_ThenItHasTheStateOfMemory()
    {
        unsafe
        {
            var registry = (MemorySharedRegistry*)Memory.SharedRegistryAddress;

            Assert.True(Memory.IsInitialized);
            Assert.True(registry->Records.State != null);
            Assert.True(registry->Generation > 0);
        }
    }

    [Fact]
    public void GivenAnEmptySharedRegistry_WhenItIsAttached_ThenMemoryIsNotInitializedInIt()
    {
        unsafe
        {
            var game = Memory.SharedRegistryAddress;
            var other = (nint)NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));

            Memory.AttachSharedRegistry(other);
            var isInitializedInOther = Memory.IsInitialized;
            Memory.AttachSharedRegistry(game);
            NativeMemory.Free((void*)other);

            Assert.False(isInitializedInOther);
            Assert.True(Memory.IsInitialized);
            Assert.Equal(game, Memory.SharedRegistryAddress);
        }
    }

    [Fact]
    public void GivenAState_WhenItIsLookedForByItsName_ThenItIsFoundAgain()
    {
        unsafe
        {
            var first = Memory.GetSharedState<long>("MemorySharedRegistryTests"u8, out _);
            *first = 42;

            var second = Memory.GetSharedState<long>("MemorySharedRegistryTests"u8, out var isNew);

            Assert.False(isNew);
            Assert.True(first == second);
            Assert.Equal(42, *second);
        }
    }

    [Fact]
    public void GivenAState_WhenAnotherSharedRegistryIsAttached_ThenThatHasAStateOfItsOwn()
    {
        unsafe
        {
            var game = Memory.SharedRegistryAddress;
            var inGame = Memory.GetSharedState<long>("MemorySharedRegistryTests"u8, out _);
            var other = (MemorySharedRegistry*)NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));

            Memory.AttachSharedRegistry((nint)other);
            var inOther = Memory.GetSharedState<long>("MemorySharedRegistryTests"u8, out var isNew);
            Memory.AttachSharedRegistry(game);
            NativeMemory.Free(other);

            Assert.True(isNew);
            Assert.True(inGame != inOther);
        }
    }

    [Fact]
    public void WhenTwoStatesAreMade_ThenEachHasItsOwnMemoryInsideTheirSharedRegistry()
    {
        unsafe
        {
            var game = Memory.SharedRegistryAddress;
            var other = (MemorySharedRegistry*)NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));
            var end = (byte*)other + sizeof(MemorySharedRegistry);

            Memory.AttachSharedRegistry((nint)other);
            var first = Memory.GetSharedState<long>("First"u8, out _);
            var second = Memory.GetSharedState<long>("Second"u8, out _);
            *first = 1;
            *second = 2;
            var firstValue = *first;
            Memory.AttachSharedRegistry(game);
            NativeMemory.Free(other);

            Assert.Equal(1, firstValue);
            Assert.True(first > (long*)other && first + 1 <= second && (byte*)(second + 1) <= end);
        }
    }
}
