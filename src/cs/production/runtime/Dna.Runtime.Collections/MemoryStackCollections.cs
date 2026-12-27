// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static class MemoryStackCollections
{
    public static ArrayDynamic<T> CreateArrayDynamic<T>(this MemoryStack stack, MemoryCallSite callSite = default)
        where T : unmanaged
    {
        var array = stack.AddArray(sizeof(T), callSite.Id);
        return array == null ? default : new ArrayDynamic<T>(array);
    }
}
