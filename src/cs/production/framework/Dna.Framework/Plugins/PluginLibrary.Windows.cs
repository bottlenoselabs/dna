// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class PluginLibrary
{
    private const int MaximumFunctionNameLength = 256;

    [SupportedOSPlatform("windows")]
    private static nint OpenOnWindows(ReadOnlySpan<byte> path)
    {
        Span<char> text = stackalloc char[Files.MaximumPathLength + 1];
        var length = StringUtf16.Write(path, text, out _);
        text[length] = '\0';
        fixed (char* start = text)
        {
            unsafe
            {
                return Kernel32.LoadLibrary(start);
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static nint FindFunctionOnWindows(nint library, ReadOnlySpan<byte> name)
    {
        if (name.Length > MaximumFunctionNameLength)
        {
            return 0;
        }

        Span<byte> terminated = stackalloc byte[MaximumFunctionNameLength + 1];
        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        fixed (byte* start = terminated)
        {
            unsafe
            {
                return Kernel32.GetProcAddress(library, start);
            }
        }
    }
}
