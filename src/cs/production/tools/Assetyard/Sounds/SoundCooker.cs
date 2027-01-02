// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard;

internal static class SoundCooker
{
    public const string CookedExtension = ".sound";
    public const string CookedMusicExtension = ".music";
    public const int HeaderSize = 2 * sizeof(int);

    private const string WavExtension = ".wav";

    public static bool IsSound(string path)
    {
        return path.EndsWith(WavExtension, StringComparison.OrdinalIgnoreCase) || IsRecipe(path) || IsMusic(path);
    }

    public static string GetCookedPath(string path)
    {
        if (IsMusic(path))
        {
            return path[..^MusicRecipe.Extension.Length] + CookedMusicExtension;
        }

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

    private static bool IsMusic(string path)
    {
        return path.EndsWith(MusicRecipe.Extension, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryRead(
        string rawPath,
        out RawSound sound,
        out string problem)
    {
        sound = default;
        if (IsMusic(rawPath))
        {
            return MusicRecipe.TryRead(File.ReadAllText(rawPath), out var music, out problem) && MusicMaker.TryMake(music, out sound, out problem);
        }

        if (!IsRecipe(rawPath))
        {
            return WavReader.TryRead(File.ReadAllBytes(rawPath), out sound, out problem);
        }

        return SoundRecipe.TryRead(File.ReadAllText(rawPath), out var layers, out problem) && SoundMaker.TryMake(layers, out sound, out problem);
    }
}
