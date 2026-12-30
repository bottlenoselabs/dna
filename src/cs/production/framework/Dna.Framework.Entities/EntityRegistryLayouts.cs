// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityRegistryLayouts
{
    public ulong Own;
    public ulong Referenced;

    public static EntityRegistryLayouts Create<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        var layouts = default(EntityRegistryLayouts);
        if (default(TDescriber).IsOwn)
        {
            layouts.Own = default(TDescriber).LayoutHash;
        }
        else
        {
            layouts.Referenced = default(TDescriber).LayoutHash;
        }

        return layouts;
    }

    public readonly bool IsChangedFrom(in EntityRegistryLayouts other)
    {
        return IsChanged(Own, other.Own) || IsChanged(Referenced, other.Referenced);
    }

    public void Add(in EntityRegistryLayouts added)
    {
        Own = Own != 0 ? Own : added.Own;
        Referenced = Referenced != 0 ? Referenced : added.Referenced;
    }

    private static bool IsChanged(ulong hash, ulong otherHash)
    {
        return hash != 0 && otherHash != 0 && hash != otherHash;
    }
}
