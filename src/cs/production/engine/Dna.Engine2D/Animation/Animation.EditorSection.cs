// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

public static partial class Animation
{
    private const int EditorFramesPerSecond = 60;
    private const int LargestNameBytes = 64;
    private const float ClipLabelSpacing = 12;

    public static void ShowEditorSection(World world)
    {
        var options = new UiPanelOptions
        {
            IsCollapsible = true,
            IsCollapsedAtFirst = true,
            IsPadded = true
        };
        if (!Ui.BeginPanel("ANIMATION"u8, options))
        {
            return;
        }

        ref readonly var clips = ref world.Get<AnimationClips>();
        ref var editing = ref world.Get<AnimationEditing>();
        ShowClips(clips, ref editing);
        if (clips.Has(editing.Clip))
        {
            ShowTimeline(
                world,
                clips,
                ref editing);
        }

        Ui.EndPanel();
    }

    private static void ShowClips(in AnimationClips clips, ref AnimationEditing editing)
    {
        Span<byte> buffer = stackalloc byte[LargestNameBytes];
        var chosen = clips.Has(editing.Clip) ? GetClipName(clips, editing.Clip, buffer) : "None"u8;
        var formOptions = new UiFormOptions { LabelWidth = Ui.MeasureText("Clip"u8).X + ClipLabelSpacing };
        Ui.BeginForm(formOptions);
        if (!Ui.BeginDropdown("Clip"u8, chosen))
        {
            Ui.EndForm();
            return;
        }

        for (var number = 1; number <= clips.Count; number++)
        {
            var clip = new AnimationClip(number);
            Ui.PushId(number);
            if (Ui.DropdownOption(GetClipName(clips, clip, buffer), clip == editing.Clip))
            {
                editing = new AnimationEditing { Clip = clip };
            }

            Ui.PopId();
        }

        Ui.EndDropdown();
        Ui.EndForm();
    }

    private static void ShowTimeline(
        World world,
        in AnimationClips clips,
        ref AnimationEditing editing)
    {
        var options = new UiTimelineOptions
        {
            DurationSeconds = clips.GetDurationSeconds(editing.Clip),
            FramesPerSecond = EditorFramesPerSecond
        };
        var seconds = editing.Seconds;
        if (!Ui.BeginTimeline("Timeline"u8, ref seconds, options))
        {
            return;
        }

        Span<byte> buffer = stackalloc byte[LargestNameBytes];
        var trackCount = clips.GetTrackCount(editing.Clip);
        for (var track = 0; track < trackCount; track++)
        {
            Ui.PushId(track);
            Ui.TimelineTrack(GetTrackName(
                clips,
                editing.Clip,
                track,
                buffer));
            var keys = clips.GetKeys(editing.Clip, track);
            for (var key = 0; key < keys.Length; key++)
            {
                var isSelected = editing.IsKeySelected && editing.Track == track && editing.Key == key;
                if (Ui.TimelineKey(keys[key].Seconds, isSelected))
                {
                    editing.IsKeySelected = true;
                    editing.Track = track;
                    editing.Key = key;
                }
            }

            Ui.PopId();
        }

        Ui.EndTimeline();
        if (seconds != editing.Seconds)
        {
            editing.Seconds = seconds;
            PoseAt(
                world,
                editing.Clip,
                seconds);
        }
    }

    private static ReadOnlySpan<byte> GetClipName(
        in AnimationClips clips,
        AnimationClip clip,
        Span<byte> buffer)
    {
        var path = clips.GetPath(clip);
        if (path.IsEmpty)
        {
            return WriteNumbered(
                "Clip "u8,
                clip.Number,
                buffer);
        }

        var name = path[(path.LastIndexOf((byte)'/') + 1)..];
        var extension = name.IndexOf((byte)'.');
        return extension < 0 ? name : name[..extension];
    }

    private static ReadOnlySpan<byte> GetTrackName(
        in AnimationClips clips,
        AnimationClip clip,
        int track,
        Span<byte> buffer)
    {
        var name = clips.GetTrackName(clip, track);
        if (!name.IsEmpty)
        {
            return name;
        }

        return WriteNumbered(
            "Track "u8,
            track,
            buffer);
    }

    private static ReadOnlySpan<byte> WriteNumbered(
        ReadOnlySpan<byte> prefix,
        int number,
        Span<byte> buffer)
    {
        prefix.CopyTo(buffer);
        var digitCount = 1;
        for (var rest = number / 10; rest > 0; rest /= 10)
        {
            digitCount++;
        }

        var end = prefix.Length + digitCount;
        var left = number;
        for (var i = end - 1; i >= prefix.Length; i--)
        {
            buffer[i] = (byte)('0' + (left % 10));
            left /= 10;
        }

        return buffer[..end];
    }
}
