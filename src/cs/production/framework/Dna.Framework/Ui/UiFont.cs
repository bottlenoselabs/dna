// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Framework;

internal static class UiFont
{
    public const int Width = 7;
    public const int Height = 12;
    public const int Advance = 6;
    public const int LineHeight = Height;
    public const int WordsPerGlyph = 3;
    public const int MaximumGlyphCount = 1024;
    public const long GlyphsSize = MaximumGlyphCount * WordsPerGlyph * sizeof(uint);

    private const int HeaderSize = 3 * sizeof(int);
    private const int BitsPerWord = 32;
    private const int UnknownCharacter = '?';

    public static bool IsLoaded => Ui.State.Font.CodePoints.IsAlive;

    public static int GlyphCount => IsLoaded ? Ui.State.Font.CodePoints.Count : 0;

    public static ReadOnlySpan<uint> Bits => Ui.State.Font.Bits.AsSpan();

    public static Result Load(ReadOnlySpan<byte> path)
    {
        var opened = Files.OpenWithoutLog(FileFolder.Assets, path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var file = opened.Value;
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        var isRead = Read(block.Bytes);
        Memory.Allocator.Free(block);
        if (!isRead)
        {
            return Error.Create(ErrorCode.FileDamaged, "The font '{0}' isn't one the Ui can draw: glyphs of {1} by {2} pixels, and at most {3} of them."u8, path, Width, Height, MaximumGlyphCount);
        }

        return Result.Success;
    }

    public static void Unload()
    {
        ref var font = ref Ui.State.Font;
        font.Bits.Destroy();
        font.CodePoints.Destroy();
        font.Bits = default;
        font.CodePoints = default;
        font.UnknownGlyph = 0;
    }

    public static int GetGlyph(Rune rune)
    {
        return GetGlyph(Ui.State.Font, rune);
    }

    public static int GetGlyph(in UiFontState font, Rune rune)
    {
        if (!font.CodePoints.IsAlive)
        {
            return 0;
        }

        var glyph = font.CodePoints.AsSpan().BinarySearch(rune.Value);
        return glyph >= 0 ? glyph : font.UnknownGlyph;
    }

    public static bool IsBlank(int glyph)
    {
        return IsBlank(Ui.State.Font, glyph);
    }

    public static bool IsBlank(in UiFontState font, int glyph)
    {
        if (!font.CodePoints.IsAlive)
        {
            return true;
        }

        var bits = font.Bits.AsSpan().Slice(glyph * WordsPerGlyph, WordsPerGlyph);
        return bits[0] == 0 && bits[1] == 0 && bits[2] == 0;
    }

    public static bool IsFilled(
        int glyph,
        int column,
        int row)
    {
        if (!IsLoaded || column is < 0 or >= Width || row is < 0 or >= Height)
        {
            return false;
        }

        var bit = (row * Width) + column;
        var word = Ui.State.Font.Bits[(glyph * WordsPerGlyph) + (bit / BitsPerWord)];
        return ((word >> (bit % BitsPerWord)) & 1) != 0;
    }

    public static int CountColumns(ReadOnlySpan<byte> utf8, out int lineCount)
    {
        var columns = 0;
        var widest = 0;
        lineCount = utf8.IsEmpty ? 0 : 1;
        var remaining = utf8;
        while (!remaining.IsEmpty && Rune.DecodeFromUtf8(remaining, out var rune, out var length) == OperationStatus.Done)
        {
            if (rune.Value == '\n')
            {
                columns = 0;
                lineCount++;
            }
            else
            {
                columns++;
                widest = Math.Max(widest, columns);
            }

            remaining = remaining[length..];
        }

        return widest;
    }

    private static bool Read(ReadOnlySpan<byte> bytes)
    {
        ref var font = ref Ui.State.Font;
        if (bytes.Length < HeaderSize)
        {
            return false;
        }

        var width = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        var height = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        var count = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
        if (width != Width || height != Height || count is <= 0 or > MaximumGlyphCount || bytes.Length != HeaderSize + (count * (1 + WordsPerGlyph) * sizeof(uint)))
        {
            return false;
        }

        font.CodePoints = ArrayFixed.Create<int>(Memory.Allocator, count);
        font.Bits = ArrayFixed.Create<uint>(Memory.Allocator, count * WordsPerGlyph);
        var codePoints = bytes[HeaderSize..];
        var bits = codePoints[(count * sizeof(int))..];
        for (var glyph = 0; glyph < count; glyph++)
        {
            _ = font.CodePoints.Add(BinaryPrimitives.ReadInt32LittleEndian(codePoints[(glyph * sizeof(int))..]));
        }

        for (var word = 0; word < count * WordsPerGlyph; word++)
        {
            _ = font.Bits.Add(BinaryPrimitives.ReadUInt32LittleEndian(bits[(word * sizeof(uint))..]));
        }

        font.UnknownGlyph = Math.Max(font.CodePoints.AsSpan().BinarySearch(UnknownCharacter), 0);
        return true;
    }
}
