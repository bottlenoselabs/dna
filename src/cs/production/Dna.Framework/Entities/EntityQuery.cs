// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityQuery
{
    internal EntityQuery(
        ulong mask,
        ulong excludedMask)
    {
        Mask = mask;
        ExcludedMask = excludedMask;
    }

    internal ulong Mask { get; }

    internal ulong ExcludedMask { get; }

    public EntityQuery With<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        if (component.IsNone)
        {
            Checks.Fail("A query was given a component that wasn't registered."u8);
            return this;
        }

        return new EntityQuery(Mask | component.Bit, ExcludedMask);
    }

    public EntityQuery Without<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        if (component.IsNone)
        {
            Checks.Fail("A query was given a component that wasn't registered."u8);
            return this;
        }

        return new EntityQuery(Mask, ExcludedMask | component.Bit);
    }

    public EntityQuery With(EntityTag tag)
    {
        if (tag.IsNone)
        {
            Checks.Fail("A query was given a tag that wasn't registered."u8);
            return this;
        }

        return new EntityQuery(Mask | tag.Bit, ExcludedMask);
    }

    public EntityQuery Without(EntityTag tag)
    {
        if (tag.IsNone)
        {
            Checks.Fail("A query was given a tag that wasn't registered."u8);
            return this;
        }

        return new EntityQuery(Mask, ExcludedMask | tag.Bit);
    }

    internal bool Matches(ulong mask)
    {
        return (mask & Mask) == Mask && (mask & ExcludedMask) == 0;
    }
}
