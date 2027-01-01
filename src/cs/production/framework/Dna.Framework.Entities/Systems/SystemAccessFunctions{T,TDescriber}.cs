// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class SystemAccessFunctions<T, TDescriber>
    where T : unmanaged
    where TDescriber : unmanaged, ISystemDescriber<T>
{
    public static void AddAccess(ref SystemAccess access)
    {
        default(TDescriber).AddAccess(ref access);
    }
}
