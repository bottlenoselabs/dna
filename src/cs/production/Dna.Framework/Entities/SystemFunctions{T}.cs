// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class SystemFunctions<T>
    where T : unmanaged, ISystem
{
    public static void Run(
        nint data,
        World world)
    {
        unsafe
        {
            ((T*)data)->Run(world);
        }
    }

    public static void Destroy(nint data)
    {
        unsafe
        {
            ((T*)data)->Destroy();
        }
    }
}
