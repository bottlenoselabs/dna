// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class JobTypes
{
    public static void Register<TJob>(StringName name)
        where TJob : unmanaged
    {
        JobTypeName<TJob>.Value = name;
    }
}
