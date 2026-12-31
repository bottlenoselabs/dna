// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct PngCode
{
    public readonly uint Bits;
    public readonly int Count;

    public PngCode(uint bits, int count)
    {
        Bits = bits;
        Count = count;
    }

    public static PngCode FromHuffman(int code, int count)
    {
        var bits = 0U;
        for (var i = 0; i < count; i++)
        {
            bits = (bits << 1) | (((uint)code >> i) & 1);
        }

        return new PngCode(bits, count);
    }

    public PngCode Then(PngCode next)
    {
        return new PngCode(Bits | (next.Bits << Count), Count + next.Count);
    }
}
