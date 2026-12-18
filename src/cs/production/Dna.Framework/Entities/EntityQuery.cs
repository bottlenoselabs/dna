// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityQuery
{
    internal EntityQuery(ulong mask)
    {
        Mask = mask;
    }

    internal ulong Mask { get; }

    public EntityQuery With<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        if (component.IsNone)
        {
            Checks.Fail("A query was given a component that wasn't registered."u8);
            return this;
        }

        return new EntityQuery(Mask | component.Bit);
    }
}
