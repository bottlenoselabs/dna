// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard;

internal static class SoundCooker
{
    public const string CookedExtension = ".sound";
    public const int HeaderSize = 2 * sizeof(int);

    private const string WavExtension = ".wav";

    public static bool IsSound(string path)
    {
        return path.EndsWith(WavExtension, StringComparison.OrdinalIgnoreCase) || IsRecipe(path);
    }

    public static string GetCookedPath(string path)
    {
        var extension = IsRecipe(path) ? SoundRecipe.Extension : WavExtension;
        return path[..^extension.Length] + CookedExtension;
    }

    public static bool Cook(string rawPath, string cookedPath)
    {
        if (!TryRead(rawPath, out var sound, out var problem))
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

    private static bool IsRecipe(string path)
    {
        return path.EndsWith(SoundRecipe.Extension, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryRead(
        string rawPath,
        out RawSound sound,
        out string problem)
    {
        if (!IsRecipe(rawPath))
        {
            return WavReader.TryRead(File.ReadAllBytes(rawPath), out sound, out problem);
        }

        sound = default;
        return SoundRecipe.TryRead(File.ReadAllText(rawPath), out var layers, out problem) && SoundMaker.TryMake(layers, out sound, out problem);
    }
}
