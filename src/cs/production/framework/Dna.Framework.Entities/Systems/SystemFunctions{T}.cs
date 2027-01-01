// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class SystemFunctions<T>
    where T : unmanaged, ISystem
{
    public static void CreateCode(out SystemCode code)
    {
        code = new SystemCode
        {
            NameHash = SystemDescriber<T>.NameHash,
            BudgetShare = T.BudgetShare,
            ProgressesPerRun = T.ProgressesPerRun,
            Describer = SystemDescriber<T>.Functions
        };
        unsafe
        {
            code.Run = &Run;
            code.Destroy = &Destroy;
            code.AccessFunction = SystemDescriber<T>.AccessFunction;
        }
    }

    public static void Run(
        nint data,
        World world)
    {
        var stackCheck = MemoryStackCheck.Begin();
        unsafe
        {
            ((T*)data)->Run(world);
        }

        stackCheck.End(SystemDescriber<T>.Functions.GetName());
    }

    public static void Destroy(nint data)
    {
        unsafe
        {
            ((T*)data)->Destroy();
        }
    }
}
