// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct NumberedGameLibrary<TSystem> : IGameLibrary
    where TSystem : unmanaged, ISystem
{
    public static int SystemCount { get; set; }

    public static int TagCount { get; set; }

    public static void RegisterEntityTypes(EntityRegistry registry)
    {
        for (var i = 0; i < TagCount; i++)
        {
            NumberedDescriber<NumberedTag<TSystem>>.Number = ulong.MaxValue - (ulong)i;
            registry.AddTag<NumberedTag<TSystem>, NumberedDescriber<NumberedTag<TSystem>>>();
        }

        for (var i = 0; i < SystemCount; i++)
        {
            NumberedDescriber<TSystem>.Number = (ulong)(i + 1);
            registry.AddSystem<TSystem, NumberedDescriber<TSystem>>();
        }
    }
}
