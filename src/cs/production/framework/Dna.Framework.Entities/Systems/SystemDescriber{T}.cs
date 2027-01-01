// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class SystemDescriber<T>
    where T : unmanaged
{
    public static EntityTypeFunctions Functions;
    public static ulong NameHash;
    public static delegate*<ref SystemAccess, void> AccessFunction;
}
