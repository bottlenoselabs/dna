// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class DiagnosticsFunctions
{
    public static StringSpan GetSource(in Diagnostics diagnostics, in DiagnosticsEntry entry)
    {
        return diagnostics.Text.Bytes.Slice(entry.TextStart, entry.SourceBytes);
    }

    public static StringSpan GetMessage(in Diagnostics diagnostics, in DiagnosticsEntry entry)
    {
        return diagnostics.Text.Bytes.Slice(entry.TextStart + entry.SourceBytes, entry.MessageBytes);
    }

    public static void AddLine(
        ref Diagnostics diagnostics,
        StringSpan line,
        StringSpan gameFolder)
    {
        var text = line.AsUtf8();
        if (text.Trim(" \t"u8).IsEmpty)
        {
            return;
        }

        if (!diagnostics.Entries.IsEmpty && DiagnosticsLineFunctions.IsContinuation(text))
        {
            Continue(ref diagnostics, text);
            return;
        }

        DiagnosticsLineFunctions.Read(
            text,
            gameFolder,
            out var read);
        CountLine(ref diagnostics, read.Level);
        if (!TryRepeatLast(ref diagnostics, read))
        {
            Add(ref diagnostics, read);
        }
    }

    public static void Clear(ref Diagnostics diagnostics)
    {
        diagnostics.FirstNumber += diagnostics.Entries.Count;
        diagnostics.Entries.Clear();
        diagnostics.TextBytes = 0;
        diagnostics.ErrorCount = 0;
        diagnostics.WarningCount = 0;
        diagnostics.InfoCount = 0;
    }

    private static void CountLine(ref Diagnostics diagnostics, LogLevel level)
    {
        switch (level)
        {
            case LogLevel.Error:
                diagnostics.ErrorCount++;
                break;
            case LogLevel.Warning:
                diagnostics.WarningCount++;
                break;
            default:
                diagnostics.InfoCount++;
                break;
        }
    }

    private static bool TryRepeatLast(ref Diagnostics diagnostics, in DiagnosticsLine line)
    {
        if (diagnostics.Entries.IsEmpty)
        {
            return false;
        }

        ref var last = ref diagnostics.Entries[diagnostics.Entries.Count - 1];
        var source = GetSource(diagnostics, last).AsUtf8();
        var isSameSource = source.StartsWith(line.Source) && source.EndsWith(line.SourceLine) && source.Length == GetSourceBytes(line);
        if (last.Level != line.Level || !isSameSource || !GetMessage(diagnostics, last).AsUtf8().SequenceEqual(line.Message))
        {
            return false;
        }

        last.Time = line.Time;
        last.Count++;
        return true;
    }

    private static void Add(ref Diagnostics diagnostics, in DiagnosticsLine line)
    {
        var sourceBytes = GetSourceBytes(line);
        MakeRoom(
            ref diagnostics,
            sourceBytes + line.Message.Length,
            1);
        var entry = new DiagnosticsEntry
        {
            Time = line.Time,
            TextStart = diagnostics.TextBytes,
            SourceBytes = sourceBytes,
            MessageBytes = line.Message.Length,
            Count = 1,
            Level = line.Level
        };
        Append(ref diagnostics, line.Source);
        if (!line.SourceLine.IsEmpty)
        {
            Append(ref diagnostics, ":"u8);
            Append(ref diagnostics, line.SourceLine);
        }

        Append(ref diagnostics, line.Message);
        _ = diagnostics.Entries.Add(entry);
    }

    private static void Continue(ref Diagnostics diagnostics, ReadOnlySpan<byte> text)
    {
        SplitRepeated(ref diagnostics);
        var bytes = text.Length + 1;
        if (diagnostics.Entries[diagnostics.Entries.Count - 1].MessageBytes + bytes > Diagnostics.MaximumMessageBytes)
        {
            return;
        }

        MakeRoom(
            ref diagnostics,
            bytes,
            0);
        ref var last = ref diagnostics.Entries[diagnostics.Entries.Count - 1];
        Append(ref diagnostics, "\n"u8);
        Append(ref diagnostics, text);
        last.MessageBytes += bytes;
    }

    private static void SplitRepeated(ref Diagnostics diagnostics)
    {
        ref readonly var last = ref diagnostics.Entries[diagnostics.Entries.Count - 1];
        if (last.Count == 1)
        {
            return;
        }

        MakeRoom(
            ref diagnostics,
            last.SourceBytes + last.MessageBytes,
            1);
        ref var repeated = ref diagnostics.Entries[diagnostics.Entries.Count - 1];
        repeated.Count--;
        var entry = new DiagnosticsEntry
        {
            Time = repeated.Time,
            TextStart = diagnostics.TextBytes,
            SourceBytes = repeated.SourceBytes,
            MessageBytes = repeated.MessageBytes,
            Count = 1,
            Level = repeated.Level
        };
        Append(ref diagnostics, diagnostics.Text.Bytes.Slice(repeated.TextStart, repeated.SourceBytes + repeated.MessageBytes));
        _ = diagnostics.Entries.Add(entry);
    }

    private static int GetSourceBytes(in DiagnosticsLine line)
    {
        return line.Source.Length + (line.SourceLine.IsEmpty ? 0 : 1 + line.SourceLine.Length);
    }

    private static void Append(ref Diagnostics diagnostics, ReadOnlySpan<byte> text)
    {
        text.CopyTo(diagnostics.Text.Bytes[diagnostics.TextBytes..]);
        diagnostics.TextBytes += text.Length;
    }

    private static void MakeRoom(
        ref Diagnostics diagnostics,
        int bytes,
        int entryCount)
    {
        while (diagnostics.Entries.Count + entryCount > Diagnostics.MaximumEntryCount || diagnostics.TextBytes + bytes > Diagnostics.MaximumTextBytes)
        {
            DropOlderHalf(ref diagnostics);
        }
    }

    private static void DropOlderHalf(ref Diagnostics diagnostics)
    {
        var entries = diagnostics.Entries.AsSpan();
        var droppedCount = entries.Length / 2;
        var droppedBytes = entries[droppedCount].TextStart;
        var text = diagnostics.Text.Bytes;
        text[droppedBytes..diagnostics.TextBytes].CopyTo(text);
        diagnostics.TextBytes -= droppedBytes;
        diagnostics.FirstNumber += droppedCount;
        entries[droppedCount..].CopyTo(entries);
        for (var i = 0; i < droppedCount; i++)
        {
            diagnostics.Entries.RemoveAt(diagnostics.Entries.Count - 1);
        }

        foreach (ref var entry in diagnostics.Entries)
        {
            entry.TextStart -= droppedBytes;
        }
    }
}
