// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct RepeatingGameLibrary<TLibrary> : IGameLibrary
    where TLibrary : IGameLibrary
{
    public static void RegisterEntityTypes(EntityRegistry registry)
    {
        TLibrary.RegisterEntityTypes(registry);
        TLibrary.RegisterEntityTypes(registry);
    }
}
