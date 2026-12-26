// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static class LogFiles
{
    private const int MaximumPathLength = 128;
    private const int MaximumHeaderLength = 512;
    private const int MaximumVersionLength = 64;

    public static void Start(ReadOnlySpan<byte> version)
    {
        if (TargetPlatform.IsBrowser || Log.HasFile)
        {
            return;
        }

        var time = DateTime.Now;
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
}
