// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Runtime.Tests;

internal readonly struct OverflowingJob : IJob
{
    private const int BytesPerCall = 1024;

    public int* Sum { get; init; }

    public void Execute()
    {
        unsafe
        {
            *Sum = Fill(1);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Fill(int depth)
    {
        Span<byte> bytes = stackalloc byte[BytesPerCall];
        bytes.Fill((byte)depth);
        return Fill(depth + 1) + bytes[depth % BytesPerCall];
    }
}
