// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityRegistrySystem
{
    public EntityRegistryLayouts Layouts;
    public SystemCode Code;

    public void Add(in EntityRegistrySystem added)
    {
        if (added.Layouts.Own != 0 || Code.NameHash == 0)
        {
            Code = added.Code;
        }

        Layouts.Add(added.Layouts);
    }
}
