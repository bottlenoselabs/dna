// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public struct SystemAccess
{
    private EntityMask _reads;
    private EntityMask _writes;

    internal bool IsAlone { get; private set; }

    internal bool UsesMemory { get; private set; }

    public void Read<T>()
        where T : unmanaged
    {
        Add<T>(ref _reads);
    }

    public void Write<T>()
        where T : unmanaged
    {
        Add<T>(ref _writes);
    }

    public void UseMemory()
    {
        UsesMemory = true;
    }

    public void RunAlone()
    {
        IsAlone = true;
    }

    internal readonly bool Reads<T>()
        where T : unmanaged
    {
        return _reads.Has(EntityComponents.GetIndex<T>());
    }

    internal readonly bool Writes<T>()
        where T : unmanaged
    {
        return _writes.Has(EntityComponents.GetIndex<T>());
    }

    private void Add<T>(ref EntityMask types)
        where T : unmanaged
    {
        var index = EntityComponents.GetIndex<T>();
        if (index < 0)
        {
            RunAlone();
            return;
        }

        types.Add(index);
    }
}
