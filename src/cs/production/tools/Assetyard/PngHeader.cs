// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard;

internal readonly struct PngHeader
{
    public const int Size = 13;
    public const int LargestSide = 16384;

    private const int BitsPerByte = 8;

    public int Width { get; private init; }

    public int Height { get; private init; }

    public int BitDepth { get; private init; }

    public PngColorType ColorType { get; private init; }

    public int SampleCount => ColorType switch
    {
        PngColorType.Color => 3,
        PngColorType.GrayAndAlpha => 2,
        PngColorType.ColorAndAlpha => 4,
        _ => 1
    };

    public int RowSize => ((Width * SampleCount * BitDepth) + BitsPerByte - 1) / BitsPerByte;

    public int BytesPerPixel => Math.Max(SampleCount * BitDepth / BitsPerByte, 1);

    public static bool TryRead(
        ReadOnlySpan<byte> bytes,
        out PngHeader header,
        out string problem)
    {
        header = default;
        problem = string.Empty;
        var width = BinaryPrimitives.ReadUInt32BigEndian(bytes);
        var height = BinaryPrimitives.ReadUInt32BigEndian(bytes[4..]);
        var bitDepth = bytes[8];
        var colorType = (PngColorType)bytes[9];
        var isInterlaced = bytes[12] != 0;
        if (width is 0 or > LargestSide || height is 0 or > LargestSide)
        {
            problem = $"is {width} by {height} pixels, and a side can be 1 to {LargestSide}";
            return false;
        }

        if (bitDepth == 16)
        {
            problem = "has 16 bits for each part of a color: save it with 8";
            return false;
        }

        if (isInterlaced)
        {
            problem = "is interlaced: save it without";
            return false;
        }

        var isPacked = colorType is PngColorType.Gray or PngColorType.Palette && bitDepth is 1 or 2 or 4;
        if (!Enum.IsDefined(colorType) || (bitDepth != BitsPerByte && !isPacked))
        {
            problem = "has colors that PNG doesn't have";
            return false;
        }

        header = new PngHeader
        {
            Width = (int)width,
            Height = (int)height,
            BitDepth = bitDepth,
            ColorType = colorType
        };
        return true;
    }
}
