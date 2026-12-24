// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityTypeRegistry
{
    private readonly EntityTypeFunctions* _describers;
    private readonly int _count;

    internal EntityTypeRegistry(Span<EntityTypeFunctions> describers)
    {
        unsafe
        {
            _describers = (EntityTypeFunctions*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(describers));
        }

        _count = describers.Length;
    }

    public void AddComponent<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        if (GameLibrary.IsListing)
        {
            GameLibrary.AddLayout<T, TDescriber>();
            return;
        }

        var index = EntityComponentIndex<T>.Register(default(TDescriber).NameHash);
        if (EntityComponents.CheckData(index, sizeof(T)))
        {
            SetDescriber(index, EntityDescriberFunctions<T, TDescriber>.Create());
        }
    }

    public void AddTag<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        if (GameLibrary.IsListing)
        {
            GameLibrary.AddLayout<T, TDescriber>();
            return;
        }

        var index = EntityComponentIndex<T>.Register(default(TDescriber).NameHash);
        if (EntityComponents.CheckTag(index))
        {
            SetDescriber(index, EntityDescriberFunctions<T, TDescriber>.Create());
        }
    }

    public void AddRelationship<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        if (GameLibrary.IsListing)
        {
            GameLibrary.AddLayout<T, TDescriber>();
            return;
        }

        var index = EntityComponentIndex<T>.Register(default(TDescriber).NameHash);
        if (EntityComponents.CheckRelationship(index))
        {
            SetDescriber(index, EntityDescriberFunctions<T, TDescriber>.Create());
        }
    }

    public void AddName<T>(ulong nameHash)
        where T : unmanaged
    {
        if (!GameLibrary.IsListing)
        {
            _ = EntityComponentIndex<T>.Register(nameHash);
        }
    }

    public void AddSystem<T, TDescriber>()
        where T : unmanaged, ISystem
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        if (GameLibrary.IsListing)
        {
            GameLibrary.AddLayout<T, TDescriber>();
            return;
        }

        SetSystemDescriber<T, TDescriber>();
        if (GameLibrary.IsRegistering)
        {
            SystemFunctions<T>.CreateState(out var system);
            GameLibrary.Add(system);
        }
    }

    public void AddParallelSystem<T, TDescriber>()
        where T : unmanaged, IParallelSystem
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        if (GameLibrary.IsListing)
        {
            GameLibrary.AddLayout<T, TDescriber>();
            return;
        }

        SetSystemDescriber<T, TDescriber>();
        if (GameLibrary.IsRegistering)
        {
            ParallelSystemFunctions<T>.CreateState(out var system);
            GameLibrary.Add(system);
        }
    }

    private static void SetSystemDescriber<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        SystemDescriber<T>.Functions = EntityDescriberFunctions<T, TDescriber>.Create();
        SystemDescriber<T>.NameHash = default(TDescriber).NameHash;
    }

    private void SetDescriber(
        int index,
        in EntityTypeFunctions functions)
    {
        if (_describers == null || index >= _count)
        {
            return;
        }

        unsafe
        {
            _describers[index] = functions;
        }
    }
}
