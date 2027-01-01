// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    public const int MaximumCrashMessageBytes = 4096;

    internal static delegate*<ReadOnlySpan<byte>, void> CrashWriter { get; set; }

    internal static delegate*<void> AfterCrash { get; set; }

    public static void Crash(ReadOnlySpan<byte> message)
    {
        var writer = CrashWriter;
        if (writer != null)
        {
            unsafe
            {
                writer(message);
            }

            return;
        }

        _ = IsFirstCrash();
        WriteCrash(message);
        WriteCallsToHere();
        if (Debugger.IsAttached)
        {
            Debugger.Break();
        }

        RunAfterCrash();
        Environment.FailFast(null);
    }

    private static void WriteCrash(ReadOnlySpan<byte> message)
    {
        var start = "crit: "u8;
        var text = message[..Utf8.FindCharacterStart(message, MaximumCrashMessageBytes)];
        Span<byte> line = stackalloc byte[start.Length + text.Length + 1];
        start.CopyTo(line);
        text.CopyTo(line[start.Length..]);
        line[^1] = (byte)'\n';
        WriteLogFile(line);
        WriteStandardError(line);
    }
}
