// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

[PublicAPI]
public static class AnimationEditor
{
    private const int EditorFramesPerSecond = 60;
    private const int LargestNameBytes = 64;
    private const float DegreesPerRadian = 180 / MathF.PI;
    private const float SecondsStep = 0.01f;
    private const float SmallestSecondsBetweenKeys = 0.001f;

    public static void ShowWindow(
        Plugin editor,
        [EndsRef] World world,
        ref AnimationEditing editing)
    {
        if (!editor.BeginWindow("Animation"u8))
        {
            return;
        }

        ref readonly var clips = ref world.Get<AnimationClips>();
        editing.Seconds = clips.Has(editing.Clip) ? Math.Min(editing.Seconds, clips.GetDurationSeconds(editing.Clip)) : 0;
        StudioUi.IsReadOnly = false;
        ShowClips(clips, ref editing);
        StudioUi.IsReadOnly = Multiplayer.IsClient;
        if (clips.Has(editing.Clip))
        {
            ShowTimeline(
                world,
                clips,
                ref editing);
            ShowTracks(clips, ref editing);
            ShowKeyButtons(
                world,
                clips,
                ref editing);
            ShowSaveButton(clips, ref editing);
            ShowKey(
                world,
                clips,
                ref editing);
        }

        editor.EndWindow();
    }

    private static void ShowClips(in AnimationClips clips, ref AnimationEditing editing)
    {
        Span<byte> buffer = stackalloc byte[LargestNameBytes];
        var chosen = clips.Has(editing.Clip) ? GetClipName(clips, editing.Clip, buffer) : "None"u8;
        var formOptions = new StudioUiFormOptions { LabelWidth = Ui.MeasureText("Clip"u8).X };
        StudioUi.BeginForm(formOptions);
        if (!StudioUi.BeginDropdown("Clip"u8, chosen))
        {
            StudioUi.EndForm();
            return;
        }

        for (var number = 1; number <= clips.Count; number++)
        {
            var clip = new AnimationClip(number);
            Ui.PushId(number);
            if (StudioUi.DropdownOption(GetClipName(clips, clip, buffer), clip == editing.Clip))
            {
                var canSave = !clips.GetPath(clip).IsEmpty && Assets.HasRaw();
                editing = new AnimationEditing
                {
                    Clip = clip,
                    CanSave = canSave
                };
            }

            Ui.PopId();
        }

        StudioUi.EndDropdown();
        StudioUi.EndForm();
    }

    private static void ShowTimeline(
        World world,
        in AnimationClips clips,
        ref AnimationEditing editing)
    {
        var options = new StudioUiTimelineOptions
        {
            DurationSeconds = clips.GetDurationSeconds(editing.Clip),
            FramesPerSecond = EditorFramesPerSecond
        };
        var seconds = editing.Seconds;
        if (!StudioUi.BeginTimeline("Timeline"u8, ref seconds, options))
        {
            return;
        }

        Span<byte> buffer = stackalloc byte[LargestNameBytes];
        var trackCount = clips.GetTrackCount(editing.Clip);
        for (var track = 0; track < trackCount; track++)
        {
            Ui.PushId(track);
            StudioUi.TimelineTrack(GetTrackName(
                clips,
                editing.Clip,
                track,
                buffer));
            var keys = clips.GetKeys(editing.Clip, track);
            for (var key = 0; key < keys.Length; key++)
            {
                var isSelected = editing.IsKeySelected && editing.Track == track && editing.Key == key;
                if (StudioUi.TimelineKey(keys[key].Seconds, isSelected))
                {
                    editing.IsKeySelected = true;
                    editing.Track = track;
                    editing.Key = key;
                    seconds = keys[key].Seconds;
                }
            }

            Ui.PopId();
        }

        StudioUi.EndTimeline();
        if (seconds != editing.Seconds)
        {
            editing.Seconds = seconds;
            Animation.PoseAt(
                world,
                editing.Clip,
                seconds);
        }
    }

    private static void BeginKeyForm()
    {
        var options = new StudioUiFormOptions { LabelWidth = Ui.MeasureText("Offset"u8).X };
        StudioUi.BeginForm(options);
    }

    private static void ShowTracks(in AnimationClips clips, ref AnimationEditing editing)
    {
        var trackCount = clips.GetTrackCount(editing.Clip);
        if (trackCount == 0)
        {
            return;
        }

        Span<byte> buffer = stackalloc byte[LargestNameBytes];
        var chosen = GetTrackName(
            clips,
            editing.Clip,
            editing.Track,
            buffer);
        BeginKeyForm();
        if (!StudioUi.BeginDropdown("Track"u8, chosen))
        {
            StudioUi.EndForm();
            return;
        }

        for (var track = 0; track < trackCount; track++)
        {
            Ui.PushId(track);
            var name = GetTrackName(
                clips,
                editing.Clip,
                track,
                buffer);
            if (StudioUi.DropdownOption(name, track == editing.Track))
            {
                editing.Track = track;
                editing.IsKeySelected = false;
            }

            Ui.PopId();
        }

        StudioUi.EndDropdown();
        StudioUi.EndForm();
    }

    private static void ShowKeyButtons(
        World world,
        in AnimationClips clips,
        ref AnimationEditing editing)
    {
        var addOptions = new StudioUiButtonOptions { IsDisabled = !CanAddKey(clips, editing) };
        if (StudioUi.Button("Add key"u8, addOptions))
        {
            clips.GetPose(
                editing.Clip,
                editing.Track,
                editing.Seconds,
                out var angle,
                out var offset);
            var key = AnimationKey.Create(
                editing.Track,
                editing.Seconds,
                angle,
                offset);
            var added = clips.AddKey(editing.Clip, key);
            editing.IsKeySelected = !added.IsError;
            editing.Key = added.IsError ? 0 : added.Value;
        }

        StudioUi.Tooltip("Adds a key to the track at the playhead"u8);
        StudioUi.SameLine();
        var removeOptions = new StudioUiButtonOptions
        {
            Kind = StudioUiButtonKind.Danger,
            IsDisabled = !editing.IsKeySelected
        };
        if (StudioUi.Button("Remove key"u8, removeOptions))
        {
            _ = clips.RemoveKey(editing.Clip, editing.Track, editing.Key);
            editing.IsKeySelected = false;
            Animation.PoseAt(
                world,
                editing.Clip,
                editing.Seconds);
        }
    }

    private static void ShowSaveButton(in AnimationClips clips, ref AnimationEditing editing)
    {
        if (!clips.IsChanged(editing.Clip))
        {
            editing.SaveError = ErrorCode.None;
        }

        StudioUi.SameLine();
        var options = new StudioUiButtonOptions
        {
            Kind = StudioUiButtonKind.Primary,
            IsDisabled = !editing.CanSave || !clips.IsChanged(editing.Clip)
        };
        if (StudioUi.Button("Save clip"u8, options))
        {
            KeepSaveResult(AnimationClipRawFile.Save(clips, editing.Clip), ref editing);
        }

        StudioUi.Tooltip("Writes the clip to its file in assets/raw"u8);
        if (!editing.CanSave)
        {
            StudioUi.Text("This clip has no raw file to save to."u8);
        }
        else if (editing.SaveError == ErrorCode.FileChanged)
        {
            ShowSaveOverButton(clips, ref editing);
        }
        else if (editing.SaveError != ErrorCode.None)
        {
            StudioUi.Text("The clip wasn't saved: the log says why."u8);
        }
    }

    private static void ShowSaveOverButton(in AnimationClips clips, ref AnimationEditing editing)
    {
        StudioUi.TextWrapped("The clip wasn't saved: its file changed since the game read it."u8);
        var options = new StudioUiButtonOptions { Kind = StudioUiButtonKind.Danger };
        if (StudioUi.Button("Save over it"u8, options))
        {
            KeepSaveResult(AnimationClipRawFile.SaveOver(clips, editing.Clip), ref editing);
        }

        StudioUi.Tooltip("Replaces the file's tracks with the clip's"u8);
    }

    private static void KeepSaveResult(in Result saved, ref AnimationEditing editing)
    {
        editing.SaveError = saved.IsError ? saved.Error.Code : ErrorCode.None;
        if (saved.IsError)
        {
            Log.Error("{0}"u8, saved.Error);
        }
    }

    private static void ShowKey(
        World world,
        in AnimationClips clips,
        ref AnimationEditing editing)
    {
        var keys = clips.GetKeys(editing.Clip, editing.Track);
        editing.IsKeySelected &= editing.Key < keys.Length;
        if (!editing.IsKeySelected)
        {
            return;
        }

        ref readonly var selected = ref keys[editing.Key];
        var key = AnimationKey.Create(
            selected.Track,
            selected.Seconds,
            selected.Angle,
            selected.Offset);
        var duration = clips.GetDurationSeconds(editing.Clip);
        var earliest = editing.Key == 0 ? 0 : keys[editing.Key - 1].Seconds + SmallestSecondsBetweenKeys;
        var latest = editing.Key == keys.Length - 1 ? duration : keys[editing.Key + 1].Seconds - SmallestSecondsBetweenKeys;
        var secondsOptions = new StudioUiNumberScrubberOptions
        {
            Step = SecondsStep,
            Precision = 3,
            Minimum = Math.Min(earliest, key.Seconds),
            Maximum = Math.Max(latest, key.Seconds),
            Unit = "s"u8
        };
        var angleOptions = new StudioUiNumberScrubberOptions
        {
            Precision = 2,
            Unit = "°"u8
        };
        var offsetOptions = new StudioUiNumberScrubberOptions
        {
            Step = 0.1f,
            Precision = 2
        };
        BeginKeyForm();
        Ui.PushId(editing.Track);
        Ui.PushId(editing.Key);
        var isMoved = StudioUi.NumberScrubber("Time"u8, ref key.Seconds, secondsOptions);
        var degrees = key.Angle * DegreesPerRadian;
        var isTurned = StudioUi.NumberScrubber("Angle"u8, ref degrees, angleOptions);
        var isOffset = StudioUi.VectorField("Offset"u8, ref key.Offset, offsetOptions);
        Ui.PopId();
        Ui.PopId();
        StudioUi.EndForm();
        if (isTurned)
        {
            key.Angle = degrees / DegreesPerRadian;
        }

        key.Seconds = Math.Min(key.Seconds, duration);
        if ((!isMoved && !isTurned && !isOffset) || clips.SetKey(editing.Clip, editing.Key, key).IsError)
        {
            return;
        }

        editing.Seconds = isMoved ? key.Seconds : editing.Seconds;
        Animation.PoseAt(
            world,
            editing.Clip,
            editing.Seconds);
    }

    private static bool CanAddKey(in AnimationClips clips, in AnimationEditing editing)
    {
        if (editing.Track >= clips.GetTrackCount(editing.Clip))
        {
            return false;
        }

        foreach (ref readonly var key in clips.GetKeys(editing.Clip, editing.Track))
        {
            if (key.Seconds == editing.Seconds)
            {
                return false;
            }
        }

        return true;
    }

    private static StringSpan GetClipName(
        in AnimationClips clips,
        AnimationClip clip,
        Span<byte> buffer)
    {
        var path = clips.GetPath(clip).AsUtf8();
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

    private static StringSpan GetTrackName(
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

    private static StringSpan WriteNumbered(
        StringSpan prefix,
        int number,
        Span<byte> buffer)
    {
        prefix.AsUtf8().CopyTo(buffer);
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
