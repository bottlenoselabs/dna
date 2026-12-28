// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct NumberedGameLibrary<TSystem> : IGameLibrary
    where TSystem : unmanaged, ISystem
{
    public static int SystemCount { get; set; }

    public static int KeysPerSystem { get; set; }

    public static void RegisterEntityTypes()
    {
        NumberedDescriber<NumberedTag<TSystem>>.Number = ulong.MaxValue;
        NumberedDescriber<NumberedTag<TSystem>>.Key = ulong.MaxValue;
        default(EntityTypeRegistry).AddTag<NumberedTag<TSystem>, NumberedDescriber<NumberedTag<TSystem>>>();
        for (var i = 0; i < SystemCount * KeysPerSystem; i++)
        {
            NumberedDescriber<TSystem>.Number = (ulong)((i / KeysPerSystem) + 1);
            NumberedDescriber<TSystem>.Key = (ulong)(i + 1);
            default(EntityTypeRegistry).AddSystem<TSystem, NumberedDescriber<TSystem>>();
        }
    }
}
