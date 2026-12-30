// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Entity : IEquatable<Entity>, IHashKey<Entity>
{
    [NotState]
    private readonly WorldState* _world;

    internal Entity(
        WorldState* world,
        int slot,
        uint generation)
    {
        _world = world;
        Slot = slot;
        Generation = generation;
    }

    public bool IsNone => _world == null;

    public bool IsAlive => !IsNone && World.Contains(this);

    public int Slot { get; }

    internal uint Generation { get; }

    private ref WorldState World
    {
        get
        {
            if (Checks.IsEnabled && _world == null)
            {
                Checks.Fail("An entity was used that is none: it wasn't made by a world, or making it failed."u8);
            }

            unsafe
            {
                return ref *_world;
            }
        }
    }

    public static bool operator ==(Entity left, Entity right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Entity left, Entity right)
    {
        return !left.Equals(right);
    }

    static bool IHashKey<Entity>.AreEqual(in Entity left, in Entity right)
    {
        return left.Equals(right);
    }

    static ulong IHashKey<Entity>.GetHash(in Entity key)
    {
        return ((ulong)key.Generation << 32) | (uint)key.Slot;
    }

    public bool Equals(Entity other)
    {
        return _world == other._world && Slot == other.Slot && Generation == other.Generation;
    }

    [EndsRef]
    public Entity Set<T>(in T value)
        where T : unmanaged
    {
        var entity = this;
        World.Set(entity, value);
        return entity;
    }

    [EndsRef]
    public Entity Add<T>()
        where T : unmanaged
    {
        var entity = this;
        World.Add<T>(entity);
        return entity;
    }

    [EndsRef]
    public Entity Add<T>(Entity target)
        where T : unmanaged
    {
        var entity = this;
        World.AddRelationship<T>(entity, target);
        return entity;
    }

    public Entity GetTarget<T>()
        where T : unmanaged
    {
        return IsNone ? default : World.GetTarget<T>(this);
    }

    [EndsRef]
    public Entity Remove<T>()
        where T : unmanaged
    {
        var entity = this;
        World.Remove<T>(entity);
        return entity;
    }

    public bool Has<T>()
        where T : unmanaged
    {
        return !IsNone && World.Has<T>(this);
    }

    public ref T Get<T>()
        where T : unmanaged
    {
        return ref World.Get<T>(this);
    }

    [EndsRef]
    public void Destroy()
    {
        if (!IsNone)
        {
            World.DestroyEntity(this);
        }
    }

    internal bool IsOf(WorldState* world)
    {
        return _world == world;
    }
}
