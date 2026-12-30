// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    [SupportedOSPlatform("macos")]
    private static ReadOnlySpan<byte> InAppBundle => ".app/Contents/MacOS/"u8;

    [SupportedOSPlatform("macos")]
    private static ReadOnlySpan<byte> OpenInFront => "/usr/bin/open\0-n\0"u8;

    [SupportedOSPlatform("macos")]
    private static ReadOnlySpan<byte> WithArguments => "--args\0"u8;

    [SupportedOSPlatform("macos")]
    private static bool StartProgramOnMacOS(
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> arguments,
        bool isInFront)
    {
        Span<byte> text = stackalloc byte[MaximumProgramLength + 64];
        var length = 0;
        var bundleEnd = path.LastIndexOf(InAppBundle);
        if (isInFront && bundleEnd >= 0)
        {
            Append(text, OpenInFront, ref length);
            Append(text, path[..(bundleEnd + ".app"u8.Length)], ref length);
            Append(text, "\0"u8, ref length);
            Append(text, WithArguments, ref length);
        }
        else
        {
            Append(text, path, ref length);
            Append(text, "\0"u8, ref length);
        }

        Append(text, arguments, ref length);
        return StartProgramOnMacOS(text[..length]);
    }

    [SupportedOSPlatform("macos")]
    private static bool StartProgramOnMacOS(Span<byte> text)
    {
        fixed (byte* start = text)
        {
            unsafe
            {
                var arguments = stackalloc byte*[MaximumProgramArgumentCount + 5];
                var count = 0;
                for (var i = 0; i < text.Length; i++)
                {
                    if (i == 0 || text[i - 1] == 0)
                    {
                        arguments[count] = start + i;
                        count++;
                    }
                }

                arguments[count] = null;
                int process;
                return Unix.CreateProcess(&process, arguments[0], null, null, arguments, *MacOS.GetEnvironment()) == 0;
            }
        }
    }

    [SupportedOSPlatform("macos")]
    private static void Append(
        Span<byte> destination,
        ReadOnlySpan<byte> text,
        ref int length)
    {
        text.CopyTo(destination[length..]);
        length += text.Length;
    }
}
