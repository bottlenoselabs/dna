// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityRegistry
{
    private static EntityRegistryState* _current;

    private readonly EntityRegistryState* _state;

    internal EntityRegistry(EntityRegistryState* state)
    {
        unsafe
        {
            _state = state;
        }
    }

    internal static EntityRegistryState* Current
    {
        get
        {
            unsafe
            {
                if (_current == null)
                {
                    _current = Memory.GetSharedState<EntityRegistryState>("EntityRegistry"u8, out _);
                }

                return _current;
            }
        }
    }

    public static void Register<T>()
        where T : unmanaged, IEntityTypeRegistration
    {
        unsafe
        {
            default(T).Register(new EntityRegistry(Current));
        }
    }

    internal static void Forget()
    {
        unsafe
        {
            _current = null;
        }
    }

    public void AddComponent<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        AddType<T, TDescriber>(EntityComponents.GetEncodedSize(sizeof(T)));
    }

    public void AddTag<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        AddType<T, TDescriber>(EntityComponents.TagSize);
    }

    public void AddRelationship<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        AddType<T, TDescriber>(EntityComponents.RelationshipCode);
    }

    public void AddName<T>(ulong nameHash)
        where T : unmanaged
    {
        var component = default(EntityRegistryComponent);
        component.NameHash = nameHash;
        Add<T>(ref component);
    }

    public void AddSystem<T, TDescriber>()
        where T : unmanaged, ISystem
        where TDescriber : unmanaged, ISystemDescriber<T>
    {
        SetSystemDescriber<T, TDescriber>();
        SystemFunctions<T>.CreateCode(out var code);
        AddSystem<T, TDescriber>(code);
    }

    public void AddParallelSystem<T, TDescriber>()
        where T : unmanaged, IParallelSystem
        where TDescriber : unmanaged, ISystemDescriber<T>
    {
        SetSystemDescriber<T, TDescriber>();
        ParallelSystemFunctions<T>.CreateCode(out var code);
        AddSystem<T, TDescriber>(code);
    }

    private static void SetSystemDescriber<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, ISystemDescriber<T>
    {
        SystemDescriber<T>.Functions = EntityDescriberFunctions<T, TDescriber>.Create();
        SystemDescriber<T>.NameHash = default(TDescriber).NameHash;
        unsafe
        {
            SystemDescriber<T>.AccessFunction = &SystemAccessFunctions<T, TDescriber>.AddAccess;
        }
    }

    private void AddType<T, TDescriber>(int encodedSize)
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        var component = new EntityRegistryComponent
        {
            NameHash = default(TDescriber).NameHash,
            Layouts = EntityRegistryLayouts.Create<T, TDescriber>(),
            Functions = EntityDescriberFunctions<T, TDescriber>.Create(),
            EncodedSize = encodedSize
        };
        Add<T>(ref component);
    }

    private void Add<T>(ref EntityRegistryComponent component)
        where T : unmanaged
    {
        unsafe
        {
            component.SetIndex = &EntityComponentIndex<T>.Set;
            var index = _state->IsBuild ? _state->FindOrAddComponent(component.NameHash) : EntityComponentIndex<T>.Register(component.NameHash);
            _state->SetComponent(index, component);
        }
    }

    private void AddSystem<T, TDescriber>(in SystemCode code)
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        var system = new EntityRegistrySystem
        {
            Layouts = EntityRegistryLayouts.Create<T, TDescriber>(),
            Code = code
        };
        unsafe
        {
            _state->AddSystem(system);
        }
    }
}
