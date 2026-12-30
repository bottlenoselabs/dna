// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Studio;

internal static class RecordingListFunctions
{
    private static readonly TimeSpan MostAge = TimeSpan.FromSeconds(1);

    public static void Update(
        ref RecordingList list,
        in GameRun run,
        StringSpan project)
    {
        var isOtherGame = project != list.Project;
        if (run.IsRunning && !isOtherGame)
        {
            list.WasRunning = true;
            return;
        }

        if (!isOtherGame && !list.WasRunning && Stopwatch.GetElapsedTime(list.ReadTimestamp) < MostAge)
        {
            return;
        }

        var isChanged = isOtherGame || list.WasRunning;
        var isRecorded = list.WasRunning && run.Kind == GameRunKind.Recording && project == run.Project;
        list.Project.Clear();
        _ = list.Project.Append(project);
        Read(ref list, isChanged);
        if (isRecorded)
        {
            ChooseIfListed(list, RecordingFiles.GetName(run.RecordingPath));
        }

        list.WasRunning = false;
        list.ReadTimestamp = Stopwatch.GetTimestamp();
    }

    public static void Choose(in RecordingList list, StringSpan name)
    {
        list.Chosen.Clear();
        _ = list.Chosen.Append(name);
    }

    public static StringSpan GetName(in RecordingList list, in Recording recording)
    {
        return list.Names.AsSpan().Slice(recording.NameStart, recording.NameLength);
    }

    public static bool CanSaveAsText(in RecordingList list)
    {
        return list.Chosen.AsUtf8().EndsWith(RecordingFiles.Extension);
    }

    public static void SaveAsText(ref RecordingList list, StringBounded result)
    {
        result.Clear();
        if (App.IsReplaying)
        {
            _ = result.Append("A replay doesn't save files."u8);
            return;
        }

        var name = list.Chosen.ToStringSpan();
        var textName = Memory.LocalStack.CreateStringBounded(name.Length);
        _ = textName.Append(name.AsUtf8()[..^RecordingFiles.Extension.Length]);
        _ = textName.Append(RecordingFiles.TextExtension);
        var path = CreatePath(list, name);
        var textPath = CreatePath(list, textName);
        if (Files.Exists(FileFolder.System, textPath))
        {
            _ = result.AppendFormat("{0} is there already."u8, textName);
        }
        else
        {
            var converted = InputRecordings.Convert(path, textPath);
            _ = converted.IsError ? result.Append(converted.Error) : result.AppendFormat("Saved in {0}, as recordings/{1}."u8, GameListFunctions.GetName(list.Project), textName);
        }

        Read(ref list, true);
        textPath.Destroy();
        path.Destroy();
        textName.Destroy();
    }

    private static StringBounded CreatePath(in RecordingList list, StringSpan name)
    {
        var path = Memory.LocalStack.CreateStringBounded(list.Project.Length + RecordingFiles.MaximumAddedBytes + name.Length);
        RecordingFiles.AppendPath(
            path,
            list.Project,
            name);
        return path;
    }

    private static void Read(ref RecordingList list, bool isChanged)
    {
        var hasNewNames = ReadNames(list);
        if (!hasNewNames && !isChanged)
        {
            return;
        }

        list.Recordings.Clear();
        AddRecordings(list);
        foreach (ref var recording in list.Recordings)
        {
            recording.Bytes = GetSize(list, GetName(list, recording));
        }

        if (!IsListed(list, list.Chosen))
        {
            Choose(list, list.Recordings.IsEmpty ? default : GetName(list, list.Recordings[0]));
        }
    }

    private static bool ReadNames(in RecordingList list)
    {
        var names = Memory.LocalStack.CreateArrayFrozen<byte>(list.Names.Capacity);
        var length = ListNames(list, names.AsSpan());
        var read = names.AsSpan()[..length];
        var hasNewNames = !read.SequenceEqual(list.Names.AsSpan());
        if (hasNewNames)
        {
            list.Names.Clear();
            _ = list.Names.AddRange(read);
        }

        names.Destroy();
        return hasNewNames;
    }

    private static int ListNames(in RecordingList list, Span<byte> names)
    {
        list.Problem.Clear();
        if (list.Project.IsEmpty)
        {
            return 0;
        }

        var folder = Memory.LocalStack.CreateStringBounded(list.Project.Length + RecordingFiles.MaximumAddedBytes);
        RecordingFiles.AppendFolder(folder, list.Project);
        var listed = Files.ListFiles(
            FileFolder.System,
            folder,
            names);
        folder.Destroy();
        if (!listed.IsError)
        {
            return listed.Value;
        }

        if (listed.Error.Code != ErrorCode.FileMissing)
        {
            _ = list.Problem.Append(listed.Error);
        }

        return 0;
    }

    private static void AddRecordings(in RecordingList list)
    {
        var names = list.Names.AsSpan();
        var start = 0;
        while (start < names.Length)
        {
            var length = names[start..].IndexOf((byte)0);
            if (RecordingFiles.IsRecording(names.Slice(start, length)))
            {
                var recording = new Recording
                {
                    NameStart = start,
                    NameLength = length
                };
                Insert(list, recording);
            }

            start += length + 1;
        }
    }

    private static long GetSize(in RecordingList list, StringSpan name)
    {
        var path = CreatePath(list, name);
        var file = Files.Open(FileFolder.System, path);
        path.Destroy();
        var size = file.GetSize();
        file.Close();
        return size.IsError ? 0 : size.Value;
    }

    private static void Insert(in RecordingList list, in Recording recording)
    {
        var recordings = list.Recordings;
        var name = GetName(list, recording).AsUtf8();
        var index = recordings.Count;
        while (index > 0 && GetName(list, recordings[index - 1]).AsUtf8().SequenceCompareTo(name) < 0)
        {
            index--;
        }

        if (index == recordings.Capacity)
        {
            return;
        }

        if (recordings.Count == recordings.Capacity)
        {
            recordings.RemoveAt(recordings.Count - 1);
        }

        _ = recordings.Insert(index, recording);
    }

    private static void ChooseIfListed(in RecordingList list, StringSpan name)
    {
        if (IsListed(list, name))
        {
            Choose(list, name);
        }
    }

    private static bool IsListed(in RecordingList list, StringSpan name)
    {
        foreach (ref readonly var recording in list.Recordings)
        {
            if (GetName(list, recording) == name)
            {
                return true;
            }
        }

        return false;
    }
}
