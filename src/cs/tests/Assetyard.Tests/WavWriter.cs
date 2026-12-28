// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Assetyard.Tests;

internal static class WavWriter
{
    public static byte[] Write(params (string Type, byte[] Data)[] chunks)
    {
        using var wav = new MemoryStream();
        wav.Write("RIFF\0\0\0\0WAVE"u8);
        foreach (var (type, data) in chunks)
        {
            wav.Write(Encoding.ASCII.GetBytes(type));
            wav.Write(BitConverter.GetBytes(data.Length));
            wav.Write(data);
            if (data.Length % 2 != 0)
            {
                wav.WriteByte(0);
            }
        }

        var bytes = wav.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), bytes.Length - 8);
        return bytes;
    }

    public static byte[] CreateFormat(
        ushort channelCount,
        uint samplesPerSecond = 48_000,
        ushort bitsPerSample = 16,
        ushort numbers = 1)
    {
        var format = new byte[16];
        BinaryPrimitives.WriteUInt16LittleEndian(format, numbers);
        BinaryPrimitives.WriteUInt16LittleEndian(format.AsSpan(2), channelCount);
        BinaryPrimitives.WriteUInt32LittleEndian(format.AsSpan(4), samplesPerSecond);
        BinaryPrimitives.WriteUInt16LittleEndian(format.AsSpan(14), bitsPerSample);
        return format;
    }
}
