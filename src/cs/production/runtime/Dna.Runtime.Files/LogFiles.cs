// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static class LogFiles
{
    public const int KeptCount = 10;

    private const int MaximumPathLength = 128;
    private const int MaximumHeaderLength = 512;
    private const int MaximumVersionLength = 64;
    private const int MaximumLogLength = DirectoryNames.MaximumNameLength + 16;

    private static ReadOnlySpan<byte> Folder => "logs"u8;

    private static ReadOnlySpan<byte> DayDigits => "0000-00-00"u8;

    private static ReadOnlySpan<byte> TimeDigits => "00-00-00-000"u8;

    public static void Start(ReadOnlySpan<byte> version)
    {
        if (TargetPlatform.IsBrowser || Log.HasFile)
        {
            return;
        }

        var time = DateTime.Now;
        DeleteOldest(KeptCount - 1);
        Span<byte> path = stackalloc byte[MaximumPathLength];
        var pathLength = WritePath(path, time, version);
        var created = Files.CreateWithoutLog(FileFolder.PlayerData, path[..pathLength]);
        if (created.IsError)
        {
            Log.Write(LogLevel.Warning, "The game's log isn't kept in a file: {0}"u8, created.Error);
            return;
        }

        Span<byte> header = stackalloc byte[MaximumHeaderLength];
        var headerLength = Strings.Format(
            header,
            "Version {0}, started at {1:yyyy-MM-dd HH:mm:ss}\n"u8,
            2,
            version,
            time,
            default,
            default,
            out var isWhole);
        if (!isWhole)
        {
            header[headerLength - 1] = (byte)'\n';
        }

        _ = created.Value.Write(header[..headerLength]);
        Log.StartFile(created.Value.Value);
    }

    public static int WritePath(
        Span<byte> destination,
        DateTime time,
        ReadOnlySpan<byte> version)
    {
        var isNamed = CanNameAFile(version);
        return Strings.Format(
            destination,
            isNamed ? "logs/{0:yyyy-MM-dd/HH-mm-ss-fff}_{1}.txt"u8 : "logs/{0:yyyy-MM-dd/HH-mm-ss-fff}.txt"u8,
            isNamed ? 2 : 1,
            time,
            version,
            default,
            default,
            out _);
    }

    public static void DeleteOldest(int keptCount)
    {
        Span<byte> log = stackalloc byte[MaximumLogLength];
        Span<byte> last = stackalloc byte[MaximumLogLength];
        var deletedCount = FindOldestAfter(default, log, out var length) - keptCount;
        for (var i = 0; i < deletedCount; i++)
        {
            Delete(log[..length]);
            log[..length].CopyTo(last);
            _ = FindOldestAfter(last[..length], log, out length);
        }
    }

    public static bool IsDay(ReadOnlySpan<byte> name)
    {
        return name.Length == DayDigits.Length && StartsLike(name, DayDigits);
    }

    public static bool IsName(ReadOnlySpan<byte> name)
    {
        return name.Length > TimeDigits.Length
            && name.EndsWith(".txt"u8)
            && name[TimeDigits.Length] is ((byte)'_' or (byte)'.')
            && StartsLike(name, TimeDigits);
    }

    private static bool StartsLike(ReadOnlySpan<byte> name, ReadOnlySpan<byte> digits)
    {
        for (var i = 0; i < digits.Length; i++)
        {
            var isDigit = name[i] is >= (byte)'0' and <= (byte)'9';
            if (digits[i] == '0' ? !isDigit : name[i] != digits[i])
            {
                return false;
            }
        }

        return true;
    }

    private static bool CanNameAFile(ReadOnlySpan<byte> version)
    {
        foreach (var character in version)
        {
            var isLetterOrDigit = character is (>= (byte)'a' and <= (byte)'z') or (>= (byte)'A' and <= (byte)'Z') or (>= (byte)'0' and <= (byte)'9');
            if (!isLetterOrDigit && character is not ((byte)'.' or (byte)'-' or (byte)'_' or (byte)'+'))
            {
                return false;
            }
        }

        return version.Length is > 0 and <= MaximumVersionLength;
    }

    private static int FindOldestAfter(
        ReadOnlySpan<byte> after,
        Span<byte> oldest,
        out int length)
    {
        length = 0;
        var count = 0;
        Span<byte> day = stackalloc byte[DirectoryNames.MaximumNameLength];
        Files.OpenNames(FileFolder.PlayerData, Folder, out var days);
        while (days.TryRead(day, out var dayLength))
        {
            if (IsDay(day[..dayLength]))
            {
                count += FindOldestOfDay(
                    day[..dayLength],
                    after,
                    oldest,
                    ref length);
            }
        }

        days.Close();
        return count;
    }

    private static int FindOldestOfDay(
        ReadOnlySpan<byte> day,
        ReadOnlySpan<byte> after,
        Span<byte> oldest,
        ref int length)
    {
        var count = 0;
        Span<byte> log = stackalloc byte[MaximumLogLength];
        day.CopyTo(log);
        log[day.Length] = (byte)'/';
        var name = log[(day.Length + 1)..];
        Span<byte> path = stackalloc byte[MaximumPathLength];
        Files.OpenNames(FileFolder.PlayerData, path[..WriteLogPath(path, day)], out var names);
        while (names.TryRead(name, out var nameLength))
        {
            var found = log[..(day.Length + 1 + nameLength)];
            if (!IsName(name[..nameLength]) || found.SequenceCompareTo(after) <= 0)
            {
                continue;
            }

            count++;
            if (length == 0 || found.SequenceCompareTo(oldest[..length]) < 0)
            {
                found.CopyTo(oldest);
                length = found.Length;
            }
        }

        names.Close();
        return count;
    }

    private static void Delete(ReadOnlySpan<byte> log)
    {
        Span<byte> path = stackalloc byte[MaximumLogLength + 8];
        var length = WriteLogPath(path, log);
        _ = Files.Delete(FileFolder.PlayerData, path[..length]);
        var dayLength = WriteLogPath(path, log[..DayDigits.Length]);
        _ = Files.DeleteEmptyFolder(FileFolder.PlayerData, path[..dayLength]);
    }

    private static int WriteLogPath(Span<byte> destination, ReadOnlySpan<byte> log)
    {
        Folder.CopyTo(destination);
        destination[Folder.Length] = (byte)'/';
        log.CopyTo(destination[(Folder.Length + 1)..]);
        return Folder.Length + 1 + log.Length;
    }
}
