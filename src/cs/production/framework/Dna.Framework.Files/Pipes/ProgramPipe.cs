// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class ProgramPipe
{
    public const int MaximumWriteBytes = 512;

    public static int Read(
        nint pipe,
        Span<byte> destination,
        out bool hasEnded)
    {
        hasEnded = false;
        if (destination.IsEmpty)
        {
            return 0;
        }

        if (TargetPlatform.IsWindows)
        {
            return ReadOnWindows(pipe, destination, out hasEnded);
        }

        if (TargetPlatform.IsUnix)
        {
            return ReadOnUnix((int)pipe, destination, out hasEnded);
        }

        hasEnded = true;
        return 0;
    }

    public static Result Write(nint pipe, ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > MaximumWriteBytes)
        {
            return Error.Create(ErrorCode.OutOfRange, "A pipe takes at most {0} bytes at once, and was given {1}."u8, MaximumWriteBytes, bytes.Length);
        }

        var isWritten = bytes.IsEmpty;
        if (!isWritten && TargetPlatform.IsWindows)
        {
            isWritten = TryWriteOnWindows(pipe, bytes);
        }
        else if (!isWritten && TargetPlatform.IsUnix)
        {
            isWritten = TryWriteOnUnix((int)pipe, bytes);
        }

        return isWritten ? Result.Success : new Error(ErrorCode.NativeFunctionFailed, "A pipe is full, or the program that reads it has ended."u8);
    }
}
