// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class EntityRegistrationFunctions<T>
    where T : unmanaged, IEntityTypeRegistration
{
    public static bool IsRegistered { get; set; }

    public static void Register(EntityTypeRegistry registry)
    {
        default(T).Register(registry);
    }
}
