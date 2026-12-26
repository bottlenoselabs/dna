// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static class LogFiles
{
    public const int KeptCount = 10;

    private const int MaximumPathLength = 128;
    private const int MaximumHeaderLength = 512;
    private const int MaximumVersionLength = 32;

    private static ReadOnlySpan<byte> Folder => "logs"u8;

    private static ReadOnlySpan<byte> TimeDigits => "0000-00-00_00-00-00-000"u8;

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
        var end = version.IndexOf((byte)'+');
        var number = end < 0 ? version : version[..end];
        var isNamed = CanNameAFile(number);
        return Strings.Format(
            destination,
            isNamed ? "logs/{0:yyyy-MM-dd_HH-mm-ss-fff}_{1}.txt"u8 : "logs/{0:yyyy-MM-dd_HH-mm-ss-fff}.txt"u8,
            isNamed ? 2 : 1,
            time,
            number,
            default,
            default,
            out _);
    }

    public static void DeleteOldest(int keptCount)
    {
        Span<byte> name = stackalloc byte[DirectoryNames.MaximumNameLength];
        Span<byte> last = stackalloc byte[DirectoryNames.MaximumNameLength];
        var deletedCount = FindOldestAfter(default, name, out var length) - keptCount;
        for (var i = 0; i < deletedCount; i++)
        {
            Delete(name[..length]);
            name[..length].CopyTo(last);
            _ = FindOldestAfter(last[..length], name, out length);
        }
    }

    public static bool IsName(ReadOnlySpan<byte> name)
    {
        if (name.Length <= TimeDigits.Length || !name.EndsWith(".txt"u8) || name[TimeDigits.Length] is not ((byte)'_' or (byte)'.'))
        {
            return false;
        }

        for (var i = 0; i < TimeDigits.Length; i++)
        {
            var isDigit = name[i] is >= (byte)'0' and <= (byte)'9';
            if (TimeDigits[i] == '0' ? !isDigit : name[i] != TimeDigits[i])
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
            if (!isLetterOrDigit && character is not ((byte)'.' or (byte)'-' or (byte)'_'))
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
        Span<byte> name = stackalloc byte[DirectoryNames.MaximumNameLength];
        Files.OpenNames(FileFolder.PlayerData, Folder, out var names);
        while (names.TryRead(name, out var nameLength))
        {
            var found = name[..nameLength];
            if (!IsName(found) || found.SequenceCompareTo(after) <= 0)
            {
                continue;
            }

            count++;
            if (length == 0 || found.SequenceCompareTo(oldest[..length]) < 0)
            {
                found.CopyTo(oldest);
                length = nameLength;
            }
        }

        names.Close();
        return count;
    }

    private static void Delete(ReadOnlySpan<byte> name)
    {
        Span<byte> path = stackalloc byte[DirectoryNames.MaximumNameLength + 8];
        Folder.CopyTo(path);
        path[Folder.Length] = (byte)'/';
        name.CopyTo(path[(Folder.Length + 1)..]);
        _ = Files.Delete(FileFolder.PlayerData, path[..(Folder.Length + 1 + name.Length)]);
    }
}
