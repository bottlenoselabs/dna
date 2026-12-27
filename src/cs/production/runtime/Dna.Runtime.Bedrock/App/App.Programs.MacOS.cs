// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class App
{
    [SupportedOSPlatform("macos")]
    private static ReadOnlySpan<byte> InAppBundle => ".app/Contents/MacOS/"u8;

    [SupportedOSPlatform("macos")]
    private static bool StartProgramOnMacOS(ReadOnlySpan<byte> path, ReadOnlySpan<byte> argument)
    {
        var bundleEnd = path.LastIndexOf(InAppBundle);
        var isInBundle = bundleEnd >= 0;
        var program = isInBundle ? path[..(bundleEnd + ".app"u8.Length)] : path;
        Span<byte> text = stackalloc byte[MaximumProgramLength + 2];
        program.CopyTo(text);
        text[program.Length] = 0;
        var argumentText = text[(program.Length + 1)..];
        argument.CopyTo(argumentText);
        argumentText[argument.Length] = 0;
        fixed (byte* open = "/usr/bin/open\0"u8)
        fixed (byte* newInstance = "-n\0"u8)
        fixed (byte* withArguments = "--args\0"u8)
        fixed (byte* programStart = text)
        fixed (byte* argumentStart = argumentText)
        {
            unsafe
            {
                var arguments = stackalloc byte*[6];
                arguments[0] = open;
                arguments[1] = newInstance;
                arguments[2] = programStart;
                arguments[3] = withArguments;
                arguments[4] = argumentStart;
                arguments[5] = null;
                if (!isInBundle)
                {
                    arguments[0] = programStart;
                    arguments[1] = argumentStart;
                    arguments[2] = null;
                }

                int process;
                return Unix.CreateProcess(&process, arguments[0], null, null, arguments, *MacOS.GetEnvironment()) == 0;
            }
        }
    }
}
