// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityRegistryComponent
{
    public ulong NameHash;
    public EntityRegistryLayouts Layouts;
    public EntityTypeFunctions Functions;
    public delegate*<int, void> SetIndex;
    public int EncodedSize;

    public void Add(in EntityRegistryComponent added)
    {
        NameHash = added.NameHash;
        unsafe
        {
            SetIndex = added.SetIndex;
            if (added.Layouts.Own != 0 || Functions.NameFunction == null)
            {
                Functions = added.Functions;
            }
        }

        EncodedSize = added.EncodedSize != 0 ? added.EncodedSize : EncodedSize;
        Layouts.Add(added.Layouts);
    }
}
