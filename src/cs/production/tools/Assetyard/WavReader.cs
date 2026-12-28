// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard;

internal static class WavReader
{
    public const int BytesPerSample = sizeof(short);

    private const int SamplesPerSecond = 48_000;
    private const int MaximumChannelCount = 2;
    private const int FileHeaderSize = 12;
    private const int ChunkHeaderSize = 8;
    private const int FormatSize = 16;
    private const ushort WholeNumbers = 1;
    private const string CutShort = "is cut short";

    public static bool TryRead(
        ReadOnlySpan<byte> wav,
        out RawSound sound,
        out string problem)
    {
        sound = default;
        if (wav.Length < FileHeaderSize || !wav.StartsWith("RIFF"u8) || !wav[ChunkHeaderSize..].StartsWith("WAVE"u8))
        {
            problem = "isn't a WAV";
            return false;
        }

        var channelCount = 0;
        var rest = wav[FileHeaderSize..];
        while (TryReadChunk(ref rest, out var type, out var data))
        {
            if (type.SequenceEqual("fmt "u8))
            {
                if (!TryReadFormat(data, out channelCount, out problem))
                {
                    return false;
                }
            }
            else if (type.SequenceEqual("data"u8))
            {
                return TryReadSamples(
                    data,
                    channelCount,
                    out sound,
                    out problem);
            }
        }

        problem = CutShort;
        return false;
    }

    private static bool TryReadChunk(
        scoped ref ReadOnlySpan<byte> rest,
        out ReadOnlySpan<byte> type,
        out ReadOnlySpan<byte> data)
    {
        type = default;
        data = default;
        if (rest.Length < ChunkHeaderSize)
        {
            return false;
        }

        var length = BinaryPrimitives.ReadUInt32LittleEndian(rest[sizeof(uint)..]);
        if (length > rest.Length - ChunkHeaderSize)
        {
            return false;
        }

        type = rest[..sizeof(uint)];
        data = rest.Slice(ChunkHeaderSize, (int)length);
        var padding = data.Length % 2;
        rest = rest[Math.Min(rest.Length, ChunkHeaderSize + data.Length + padding)..];
        return true;
    }

    private static bool TryReadFormat(
        ReadOnlySpan<byte> format,
        out int channelCount,
        out string problem)
    {
        channelCount = 0;
        if (format.Length < FormatSize)
        {
            problem = CutShort;
            return false;
        }

        var numbers = BinaryPrimitives.ReadUInt16LittleEndian(format);
        var samplesPerSecond = BinaryPrimitives.ReadUInt32LittleEndian(format[4..]);
        var bitsPerSample = BinaryPrimitives.ReadUInt16LittleEndian(format[14..]);
        channelCount = BinaryPrimitives.ReadUInt16LittleEndian(format[2..]);
        if (numbers != WholeNumbers || bitsPerSample != BytesPerSample * 8)
        {
            problem = "isn't made of 16-bit samples: save it as 16-bit PCM";
            return false;
        }

        if (samplesPerSecond != SamplesPerSecond)
        {
            problem = $"has {samplesPerSecond} samples a second: save it with {SamplesPerSecond}";
            return false;
        }

        if (channelCount is < 1 or > MaximumChannelCount)
        {
            problem = $"has {channelCount} channels: save it as mono or stereo";
            return false;
        }

        problem = string.Empty;
        return true;
    }

    private static bool TryReadSamples(
        ReadOnlySpan<byte> samples,
        int channelCount,
        out RawSound sound,
        out string problem)
    {
        sound = default;
        if (channelCount == 0)
        {
            problem = "has samples before their format";
            return false;
        }

        if (samples.IsEmpty)
        {
            problem = "has no samples";
            return false;
        }

        if (samples.Length % (channelCount * BytesPerSample) != 0)
        {
            problem = CutShort;
            return false;
        }

        problem = string.Empty;
        sound = new RawSound
        {
            ChannelCount = channelCount,
            Samples = samples.ToArray()
        };
        return true;
    }
}
