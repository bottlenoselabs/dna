// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Engine2D.Tests;

internal struct SavingGame : IGame
{
    public static string MapPath { get; set; } = string.Empty;

    public static string ClipPath { get; set; } = string.Empty;

    public static bool IsMapSaved { get; private set; }

    public static bool IsClipSaved { get; private set; }

    public static int Run()
    {
        var map = Map.ReadFromFile(Encoding.UTF8.GetBytes(MapPath)).Value;
        IsMapSaved = !MapRawFile.SaveOver(ref map).IsError;
        map.Destroy();

        var clips = AnimationClips.Create(4);
        var clip = clips.AddFromFile(Encoding.UTF8.GetBytes(ClipPath)).Value;
        var isRemoved = !clips.RemoveKey(clip, 1, 0).IsError;
        IsClipSaved = isRemoved && !clips.SaveOverRawFile(clip).IsError && !clips.IsChanged(clip);
        clips.Destroy();
        return 0;
    }
}
