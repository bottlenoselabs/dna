// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly unsafe struct TestEntityRegistry
{
    private readonly MemoryBlock _block;

    private TestEntityRegistry(MemoryBlock block)
    {
        _block = block;
    }

    public ref EntityRegistryState State => ref *Address;

    public EntityRegistryState* Address => (EntityRegistryState*)_block.Address;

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
        TLibrary.RegisterEntityTypes(new EntityRegistry(registry.Address));
        return registry;
    }

    public static TestEntityRegistry CreateCopy()
    {
        var registry = new TestEntityRegistry(Memory.Allocator.Allocate<EntityRegistryState>(1));
        registry.State = *EntityRegistry.Current;
        return registry;
    }

    public bool IsSameAs(EntityRegistryState* other)
    {
        var size = sizeof(EntityRegistryState);
        return new ReadOnlySpan<byte>(Address, size).SequenceEqual(new ReadOnlySpan<byte>(other, size));
    }

    public void Restore()
    {
        *EntityRegistry.Current = State;
        Destroy();
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_block);
    }
}
