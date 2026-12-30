// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class ProgramPipe
{
    private const short ReadEvent = 1;
    private const short WriteEvent = 4;
    private const int BrokenPipeSignal = 13;
    private const nint IgnoreAction = 1;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static int ReadOnUnix(
        int descriptor,
        Span<byte> destination,
        out bool hasEnded)
    {
        hasEnded = false;
        if (!IsReady(descriptor, ReadEvent))
        {
            return 0;
        }

        nint read;
        fixed (byte* start = destination)
        {
            unsafe
            {
                read = Unix.ReadDescriptor(descriptor, start, (nuint)destination.Length);
            }
        }

        hasEnded = read <= 0;
        return hasEnded ? 0 : (int)read;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool TryWriteOnUnix(int descriptor, ReadOnlySpan<byte> bytes)
    {
        if (!IsReady(descriptor, WriteEvent))
        {
            return false;
        }

        _ = Unix.SetSignalAction(BrokenPipeSignal, IgnoreAction);
        fixed (byte* start = bytes)
        {
            unsafe
            {
                return Unix.WriteDescriptor(descriptor, start, bytes.Length) == bytes.Length;
            }
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool IsReady(int descriptor, short events)
    {
        var poll = new PollDescriptor
        {
            Descriptor = descriptor,
            Events = events
        };
        unsafe
        {
            return Unix.WaitForDescriptors(&poll, 1, 0) > 0;
        }
    }
}
