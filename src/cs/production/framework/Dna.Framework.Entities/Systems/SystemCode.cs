// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal struct SystemCode
{
    public ulong NameHash;
    public float BudgetShare;
    public int ProgressesPerRun;
    public delegate*<nint, World, void> Run;
    public delegate*<nint, void> Destroy;
    public delegate*<ref SystemAccess, void> AccessFunction;
    public EntityTypeFunctions Describer;

    public readonly SystemAccess GetAccess()
    {
        var access = default(SystemAccess);
        unsafe
        {
            if (AccessFunction == null)
            {
                access.RunAlone();
            }
            else
            {
                AccessFunction(ref access);
            }
        }

        return access;
    }
}
