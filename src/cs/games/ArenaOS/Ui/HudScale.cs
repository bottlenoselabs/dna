// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class HudScale
{
    public const float Smallest = 80;
    public const float Largest = 150;
    public const float Step = 10;
    public const float Default = 100;

    private const int MaximumLength = 3;

    private static ReadOnlySpan<byte> Path => "hud-scale.txt"u8;

    private static bool IsKept => Game.HasWindow && !Game.IsRecordingOrReplaying;

    public static float Read()
    {
        if (!IsKept || Game.IsSafeMode || !Files.Exists(FileFolder.PlayerData, Path))
        {
            return Default;
        }

        Span<byte> text = stackalloc byte[MaximumLength];
        var file = Files.Open(FileFolder.PlayerData, Path);
        var read = file.Read(text, 0);
        file.Close();
        if (!read.TryGetValue(out var length) || length == 0)
        {
            return Default;
        }

        var percent = 0;
        foreach (var digit in text[..length])
        {
            if (!char.IsAsciiDigit((char)digit))
            {
                return Default;
            }

            percent = (percent * 10) + digit - '0';
        }

        return Math.Clamp(percent, Smallest, Largest);
    }

    public static void Write(float percent)
    {
        if (!IsKept)
        {
            return;
        }

        var text = Memory.LocalStack.CreateStringBounded(MaximumLength);
        _ = text.AppendFormat("{0}"u8, (int)percent);
        var replaced = Files.Replace(FileFolder.PlayerData, Path, text.AsUtf8());
        text.Destroy();
        if (replaced.IsError)
        {
            Log.Warning("The next game won't have this HUD scale: {0}"u8, replaced.Error);
        }
    }
}
