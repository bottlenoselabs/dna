// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard;

internal static class SoundCooker
{
    public const string CookedExtension = ".sound";
    public const int HeaderSize = 2 * sizeof(int);

    private const string RawExtension = ".wav";

    public static bool IsSound(string path)
    {
        return path.EndsWith(RawExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static bool Cook(string rawPath, string cookedPath)
    {
        if (!WavReader.TryRead(File.ReadAllBytes(rawPath), out var sound, out var problem))
        {
            CookProblems.Write($"assetyard: The sound '{rawPath}' {problem}.");
            return false;
        }

        var sampleCount = sound.Samples.Length / (sound.ChannelCount * WavReader.BytesPerSample);
        var bytes = new byte[HeaderSize + sound.Samples.Length];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, sound.ChannelCount);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(sizeof(int)), sampleCount);
        sound.Samples.CopyTo(bytes, HeaderSize);
        File.WriteAllBytes(cookedPath, bytes);
        return true;
    }
}
