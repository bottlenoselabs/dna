// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class ParentProgram
{
    private const int StandardInputNumber = -10;
    private const int StandardOutputNumber = -11;
    private const int StandardInput = 0;
    private const int StandardOutput = 1;

    public static int ReadInput(Span<byte> destination, out bool hasEnded)
    {
        var input = TargetPlatform.IsWindows ? Kernel32.GetStandardHandle(StandardInputNumber) : StandardInput;
        return ProgramPipe.Read(input, destination, out hasEnded);
    }

    public static Result WriteOutput(ReadOnlySpan<byte> bytes)
    {
        var output = TargetPlatform.IsWindows ? Kernel32.GetStandardHandle(StandardOutputNumber) : StandardOutput;
        return ProgramPipe.Write(output, bytes);
    }

    public static void WriteErrors(ReadOnlySpan<byte> bytes)
    {
        Process.WriteStandardError(bytes);
    }
}
