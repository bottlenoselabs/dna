// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class DiagnosticsLineFunctions
{
    private const int TimeBytes = 12;
    private const int LevelBytes = 4;

    private static ReadOnlySpan<byte> CrashStart => "crit: "u8;

    private static ReadOnlySpan<byte> ExceptionStart => "Unhandled exception. "u8;

    private static ReadOnlySpan<byte> CallsStart => "at +0x"u8;

    private static ReadOnlySpan<byte> CrashPlaceStart => "crashed at "u8;

    private static ReadOnlySpan<byte> NoteWord => "): note: "u8;

    private static ReadOnlySpan<byte> SourceStart => " ("u8;

    private static ReadOnlySpan<byte> SourceEnd => "): "u8;

    private static ReadOnlySpan<byte> MessageStart => ": "u8;

    private static ReadOnlySpan<byte> ErrorWord => ": error"u8;

    private static ReadOnlySpan<byte> WarningWord => ": warning"u8;

    private static ReadOnlySpan<byte> ProjectStart => " ["u8;

    private static ReadOnlySpan<byte> ProjectEnd => "proj]"u8;

    public static bool IsContinuation(ReadOnlySpan<byte> text)
    {
        var isIndented = text.StartsWith((byte)' ') || text.StartsWith((byte)'\t');
        return isIndented || text.StartsWith(CallsStart) || text.StartsWith(CrashPlaceStart) || text.IndexOf(NoteWord) >= 0;
    }

    public static void Read(
        ReadOnlySpan<byte> text,
        StringSpan gameFolder,
        out DiagnosticsLine line)
    {
        if (TryReadLog(text, out line) || TryReadProblem(text, gameFolder.AsUtf8(), out line))
        {
            return;
        }

        var isCrash = text.StartsWith(CrashStart);
        var isError = isCrash || text.StartsWith(ExceptionStart);
        line = new DiagnosticsLine
        {
            Message = isCrash ? text[CrashStart.Length..] : text,
            Time = LocalTime.Now,
            Level = isError ? LogLevel.Error : LogLevel.Info
        };
    }

    private static bool TryReadLog(ReadOnlySpan<byte> text, out DiagnosticsLine line)
    {
        line = default;
        if (text.Length < TimeBytes + LevelBytes + 1 || !TryReadTime(text[..TimeBytes], out line.Time) || text[TimeBytes] != (byte)' ')
        {
            return false;
        }

        var rest = text[(TimeBytes + 1)..];
        line.Level = ReadLevel(rest[..LevelBytes]);
        rest = rest[LevelBytes..];
        if (rest.StartsWith(SourceStart))
        {
            var end = rest.IndexOf(SourceEnd);
            if (end < 0)
            {
                return false;
            }

            line.Source = rest[SourceStart.Length..end];
            rest = rest[(end + 1)..];
        }

        if (line.Level == LogLevel.None || !rest.StartsWith(MessageStart))
        {
            return false;
        }

        line.Message = rest[MessageStart.Length..];
        return true;
    }

    private static bool TryReadTime(ReadOnlySpan<byte> text, out LocalTime time)
    {
        var isRead = TryReadNumber(text[..2], out var hours)
            & TryReadNumber(text[3..5], out var minutes)
            & TryReadNumber(text[6..8], out var seconds)
            & TryReadNumber(text[9..], out var milliseconds);
        var timeOfDay = new TimeSpan(
            0,
            hours,
            minutes,
            seconds,
            milliseconds);
        time = new LocalTime(timeOfDay.Ticks);
        return isRead && text[2] == (byte)':' && text[5] == (byte)':' && text[8] == (byte)'.';
    }

    private static bool TryReadNumber(ReadOnlySpan<byte> digits, out int number)
    {
        return Utf8.ReadInteger(digits, out number) == digits.Length && number >= 0;
    }

    private static LogLevel ReadLevel(ReadOnlySpan<byte> name)
    {
        if (name.SequenceEqual("fail"u8))
        {
            return LogLevel.Error;
        }

        if (name.SequenceEqual("warn"u8))
        {
            return LogLevel.Warning;
        }

        if (name.SequenceEqual("info"u8))
        {
            return LogLevel.Info;
        }

        return name.SequenceEqual("dbug"u8) ? LogLevel.Debug : LogLevel.None;
    }

    private static bool TryReadProblem(
        ReadOnlySpan<byte> text,
        ReadOnlySpan<byte> gameFolder,
        out DiagnosticsLine line)
    {
        line = default;
        line.Time = LocalTime.Now;
        var errorStart = text.IndexOf(ErrorWord);
        var warningStart = text.IndexOf(WarningWord);
        var isWarning = warningStart >= 0 && (errorStart < 0 || warningStart < errorStart);
        line.Level = isWarning ? LogLevel.Warning : LogLevel.Error;
        var wordStart = isWarning ? warningStart : errorStart;
        var word = isWarning ? WarningWord : ErrorWord;
        if (wordStart < 0)
        {
            return false;
        }

        var message = text[(wordStart + word.Length)..].TrimStart((byte)' ');
        var codeLength = message.IndexOf((byte)':');
        if (codeLength < 0 || message[..codeLength].TrimEnd((byte)' ').Contains((byte)' '))
        {
            return false;
        }

        line.Message = RemoveProject(codeLength == 0 ? message[1..] : message).Trim((byte)' ');
        line.Source = TakePlace(text[..wordStart].TrimEnd((byte)' '), out line.SourceLine);
        line.Source = Shorten(line.Source, gameFolder);
        return true;
    }

    private static ReadOnlySpan<byte> RemoveProject(ReadOnlySpan<byte> message)
    {
        var projectStart = message.LastIndexOf(ProjectStart);
        return projectStart >= 0 && message.EndsWith(ProjectEnd) ? message[..projectStart] : message;
    }

    private static ReadOnlySpan<byte> TakePlace(ReadOnlySpan<byte> place, out ReadOnlySpan<byte> line)
    {
        line = default;
        var lineStart = place.LastIndexOf((byte)'(');
        if (lineStart < 0 || !place.EndsWith((byte)')'))
        {
            return place;
        }

        var numbers = place[(lineStart + 1)..^1];
        var length = Utf8.ReadInteger(numbers, out int _);
        if (length == 0)
        {
            return place;
        }

        line = numbers[..length];
        return place[..lineStart];
    }

    private static ReadOnlySpan<byte> Shorten(ReadOnlySpan<byte> path, ReadOnlySpan<byte> gameFolder)
    {
        var isInGame = path.Length > gameFolder.Length + 1 && path.StartsWith(gameFolder) && path[gameFolder.Length] is (byte)'/' or (byte)'\\';
        return isInGame ? path[(gameFolder.Length + 1)..] : path[(path.LastIndexOfAny((byte)'/', (byte)'\\') + 1)..];
    }
}
