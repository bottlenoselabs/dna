// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityRegistryState
{
    public const int MaximumSystemKindCount = 256;

    public EntityRegistryComponents Components;
    public EntityRegistrySystems Systems;
    public int ComponentCount;
    public int SystemCount;
    public bool IsBuild;
    public bool IsFull;

    private static Error TooManyKinds => Error.Create(ErrorCode.OutOfRange, "A game can have at most {0} kinds of components, tags and relationships, and {1} kinds of systems, and it has more."u8, World.MaximumComponentCount, MaximumSystemKindCount);

    public void StartBuild()
    {
        this = default;
        IsBuild = true;
    }

    public int FindOrAddComponent(ulong nameHash)
    {
        for (var i = 0; i < ComponentCount; i++)
        {
            if (Components[i].NameHash == nameHash)
            {
                return i;
            }
        }

        if (ComponentCount == World.MaximumComponentCount)
        {
            IsFull = true;
            return -1;
        }

        ComponentCount++;
        return ComponentCount - 1;
    }

    public void SetComponent(int index, in EntityRegistryComponent component)
    {
        if (index < 0)
        {
            return;
        }

        if (!IsBuild)
        {
            EntityComponents.SetKind(index, component.EncodedSize);
        }

        Components[index].Add(component);
    }

    public readonly int FindSystem(ulong nameHash)
    {
        for (var i = 0; i < SystemCount; i++)
        {
            if (Systems[i].Code.NameHash == nameHash)
            {
                return i;
            }
        }

        return -1;
    }

    public int AddSystem(in EntityRegistrySystem system)
    {
        var index = FindSystem(system.Code.NameHash);
        if (index < 0)
        {
            if (SystemCount == MaximumSystemKindCount)
            {
                IsFull = true;
                return -1;
            }

            index = SystemCount;
            SystemCount++;
        }

        Systems[index].Add(system);
        return index;
    }

    public readonly void UseSystem(ref SystemState system)
    {
        var index = FindSystem(system.Code.NameHash);
        if (index >= 0)
        {
            system.Code = Systems[index].Code;
        }

        system.Access = system.Code.GetAccess();
    }

    public Result Take(in EntityRegistryState build)
    {
        var result = CheckBuild(build);
        if (result.IsError)
        {
            return result.Error;
        }

        for (var i = 0; i < build.ComponentCount; i++)
        {
            ref readonly var component = ref build.Components[i];
            var index = EntityComponents.FindOrAdd(component.NameHash, -1);
            unsafe
            {
                component.SetIndex(index);
                SetComponent(index, component);
                if (component.Functions.NameFunction != null)
                {
                    Components[index].Functions = component.Functions;
                }
            }
        }

        for (var i = 0; i < build.SystemCount; i++)
        {
            ref readonly var system = ref build.Systems[i];
            if (system.Code.ProgressesPerRun < 1)
            {
                Log.Error("The system '{0}' isn't the library's, because that one runs once in fewer than one progress."u8, system.Code.Describer.GetName());
                continue;
            }

            var index = AddSystem(system);
            Systems[index].Code = system.Code;
        }

        WorldList.ReplaceSystems();
        return Result.Success;
    }

    private readonly Result CheckBuild(in EntityRegistryState build)
    {
        if (build.IsFull)
        {
            return TooManyKinds;
        }

        var newComponentCount = 0;
        for (var i = 0; i < build.ComponentCount; i++)
        {
            ref readonly var component = ref build.Components[i];
            var index = EntityComponents.Find(component.NameHash);
            if (index < 0)
            {
                newComponentCount++;
            }
            else if (EntityComponents.IsOtherKind(index, component.EncodedSize) || component.Layouts.IsChangedFrom(Components[index].Layouts))
            {
                return CreateChanged(component.Functions);
            }
        }

        var newSystemCount = 0;
        for (var i = 0; i < build.SystemCount; i++)
        {
            ref readonly var system = ref build.Systems[i];
            var index = FindSystem(system.Code.NameHash);
            if (index < 0)
            {
                newSystemCount++;
            }
            else if (system.Layouts.IsChangedFrom(Systems[index].Layouts))
            {
                return CreateChanged(system.Code.Describer);
            }
        }

        if (newComponentCount > World.MaximumComponentCount - EntityComponents.Count || newSystemCount > MaximumSystemKindCount - SystemCount)
        {
            return new Error(ErrorCode.OutOfRange, "There's no room left for the components and systems that are new since the game started: close the game and build all of it."u8);
        }

        return Result.Success;
    }

    private static Error CreateChanged(in EntityTypeFunctions type)
    {
        return Error.Create(ErrorCode.WrongVersion, "The fields of '{0}', or of something in it, changed: close the game and build all of it."u8, type.GetName());
    }
}
