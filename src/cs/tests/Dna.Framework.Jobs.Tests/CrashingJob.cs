// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct CrashingJob : IJob
{
    public int* Sum { get; init; }

    public int BytesPerCall { get; init; }

    public void Execute()
    {
        unsafe
        {
            if (BytesPerCall == 0)
            {
                *(int*)(nint)8 = 1;
            }

            *Sum = Fill(1, BytesPerCall);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Fill(int depth, int bytesPerCall)
    {
        Span<byte> bytes = stackalloc byte[bytesPerCall];
        bytes.Fill((byte)depth);
        return Fill(depth + 1, bytesPerCall) + bytes[depth % bytesPerCall];
    }
}
