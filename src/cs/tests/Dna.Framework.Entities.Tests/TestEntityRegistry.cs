// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct TestEntityRegistry
{
    private readonly MemoryBlock _block;

    private TestEntityRegistry(MemoryBlock block)
    {
        _block = block;
    }

    public ref EntityRegistryState State
    {
        get
        {
            unsafe
            {
                return ref *(EntityRegistryState*)Address;
            }
        }
    }

    public nint Address
    {
        get
        {
            unsafe
            {
                return (nint)_block.Address;
            }
        }
    }

    public static TestEntityRegistry CreateBuild()
    {
        var registry = CreateCopy();
        registry.State.StartBuild();
        return registry;
    }

    public static TestEntityRegistry CreateBuild<TLibrary>()
        where TLibrary : IGameLibrary
    {
        var registry = CreateBuild();
        unsafe
        {
            TLibrary.RegisterEntityTypes(new EntityRegistry((EntityRegistryState*)registry.Address));
        }

        return registry;
    }

    public static TestEntityRegistry CreateCopy()
    {
        var registry = new TestEntityRegistry(Memory.Allocator.Allocate<EntityRegistryState>(1));
        unsafe
        {
            registry.State = *EntityRegistry.Current;
        }

        return registry;
    }

    public bool IsSameAsCurrent()
    {
        unsafe
        {
            return _block.Bytes.SequenceEqual(new ReadOnlySpan<byte>(EntityRegistry.Current, sizeof(EntityRegistryState)));
        }
    }

    public void Restore()
    {
        unsafe
        {
            *EntityRegistry.Current = State;
        }

        Destroy();
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_block);
    }
}
