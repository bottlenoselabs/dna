// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Engine2D.Editor.Tests;

internal struct SavingGame : IApp
{
    public static string MapPath { get; set; } = string.Empty;

    public static string ClipPath { get; set; } = string.Empty;

    public static bool IsMapSaved { get; private set; }

    public static bool IsClipSaved { get; private set; }

    public static bool IsClipUnsavedOnlyBefore { get; private set; }

    public static int Run()
    {
        var map = Map.ReadFromFile(Encoding.UTF8.GetBytes(MapPath)).Value;
        IsMapSaved = !MapRawFile.SaveOver(ref map).IsError;
        map.Destroy();

        var clips = AnimationClips.Create(4);
        var clip = clips.AddFromFile(Encoding.UTF8.GetBytes(ClipPath)).Value;
        var isRemoved = !clips.RemoveKey(clip, 1, 0).IsError;
        var isUnsavedBefore = AnimationEditor.HasUnsavedEdits(clips);
        IsClipSaved = isRemoved && !AnimationClipRawFile.SaveOver(clips, clip).IsError && !clips.IsChanged(clip);
        IsClipUnsavedOnlyBefore = isUnsavedBefore && !AnimationEditor.HasUnsavedEdits(clips);
        clips.Destroy();
        return 0;
    }
}
