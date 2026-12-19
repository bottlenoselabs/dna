// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class EntityDescriberFunctions<T, TDescriber>
    where T : unmanaged
    where TDescriber : unmanaged, IEntityTypeDescriber<T>
{
    public static EntityTypeFunctions Create()
    {
        var functions = default(EntityTypeFunctions);
        unsafe
        {
            functions.NameFunction = &GetName;
            functions.DescribeFunction = &Describe;
        }

        return functions;
    }

    private static ReadOnlySpan<byte> GetName()
    {
        return default(TDescriber).Name;
    }

    private static void Describe(
        nint data,
        EntityFields fields)
    {
        unsafe
        {
            default(TDescriber).Describe(in *(T*)data, fields);
        }
    }
}
