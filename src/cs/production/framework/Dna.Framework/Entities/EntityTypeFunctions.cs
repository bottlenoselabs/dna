// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityTypeFunctions
{
    public delegate*<ReadOnlySpan<byte>> NameFunction;
    public delegate*<nint, EntityFields, void> DescribeFunction;

    public readonly ReadOnlySpan<byte> GetName()
    {
        unsafe
        {
            return NameFunction != null ? NameFunction() : default;
        }
    }

    public readonly void Describe(
        nint data,
        EntityFields fields)
    {
        unsafe
        {
            if (DescribeFunction != null && data != 0)
            {
                DescribeFunction(data, fields);
            }
        }
    }
}
