// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct EntityKind
{
    private readonly EntityMask _mask;

    private EntityKind(in EntityMask mask)
    {
        _mask = mask;
    }

    internal EntityMask Mask => _mask;

    public EntityKind With<T>()
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        if (!EntityComponents.CheckData(index, sizeof(T)))
        {
            return this;
        }

        var mask = _mask;
        mask.Add(index);
        return new EntityKind(mask);
    }
}
