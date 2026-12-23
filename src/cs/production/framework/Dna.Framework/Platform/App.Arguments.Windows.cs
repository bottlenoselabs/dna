// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class App
{
    [SupportedOSPlatform("windows")]
    public static int SplitArgumentsOnWindows(ReadOnlySpan<char> commandLine, Span<byte> destination)
    {
        var index = SkipProgramName(commandLine);
        var length = 0;
        while (true)
        {
            while (index < commandLine.Length && commandLine[index] is ' ' or '\t')
            {
                index++;
            }

            if (index >= commandLine.Length)
            {
                return length;
            }

            if (!SplitArgument(commandLine, ref index, destination, ref length) || !AppendArgument(default, destination, ref length))
            {
                return -1;
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static int ReadArgumentsOnWindows(Span<byte> destination)
    {
        unsafe
        {
            var commandLine = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(GetCommandLine());
            return SplitArgumentsOnWindows(commandLine, destination);
        }
    }

    [SupportedOSPlatform("windows")]
    private static int SkipProgramName(ReadOnlySpan<char> commandLine)
    {
        if (commandLine.IsEmpty)
        {
            return 0;
        }

        if (commandLine[0] == '"')
        {
            var closingQuote = commandLine[1..].IndexOf('"');
            return closingQuote < 0 ? commandLine.Length : closingQuote + 2;
        }

        var end = commandLine.IndexOfAny(' ', '\t');
        return end < 0 ? commandLine.Length : end;
    }

    [SupportedOSPlatform("windows")]
    private static bool SplitArgument(
        ReadOnlySpan<char> commandLine,
        ref int index,
        Span<byte> destination,
        ref int length)
    {
        var isQuoted = false;
        while (index < commandLine.Length)
        {
            var character = commandLine[index];
            if (!isQuoted && character is ' ' or '\t')
            {
                return true;
            }

            var isWritten = character switch
            {
                '\\' => WriteBackslashes(commandLine, ref index, destination, ref length),
                '"' => WriteQuote(commandLine, ref index, ref isQuoted, destination, ref length),
                _ => WriteCharacter(commandLine, ref index, destination, ref length)
            };
            if (!isWritten)
            {
                return false;
            }
        }

        return true;
    }

    [SupportedOSPlatform("windows")]
    private static bool WriteBackslashes(
        ReadOnlySpan<char> commandLine,
        ref int index,
        Span<byte> destination,
        ref int length)
    {
        var start = index;
        while (index < commandLine.Length && commandLine[index] == '\\')
        {
            index++;
        }

        var count = index - start;
        var isBeforeQuote = index < commandLine.Length && commandLine[index] == '"';
        var writtenCount = isBeforeQuote ? count / 2 : count;
        for (var i = 0; i < writtenCount; i++)
        {
            if (!WriteByte((byte)'\\', destination, ref length))
            {
                return false;
            }
        }

        if (!isBeforeQuote || count % 2 == 0)
        {
            return true;
        }

        index++;
        return WriteByte((byte)'"', destination, ref length);
    }

    [SupportedOSPlatform("windows")]
    private static bool WriteQuote(
        ReadOnlySpan<char> commandLine,
        ref int index,
        ref bool isQuoted,
        Span<byte> destination,
        ref int length)
    {
        index++;
        if (isQuoted && index < commandLine.Length && commandLine[index] == '"')
        {
            index++;
            return WriteByte((byte)'"', destination, ref length);
        }

        isQuoted = !isQuoted;
        return true;
    }

    [SupportedOSPlatform("windows")]
    private static bool WriteCharacter(
        ReadOnlySpan<char> commandLine,
        ref int index,
        Span<byte> destination,
        ref int length)
    {
        var isPair = char.IsHighSurrogate(commandLine[index]) && index + 1 < commandLine.Length && char.IsLowSurrogate(commandLine[index + 1]);
        var count = isPair ? 2 : 1;
        var characters = commandLine.Slice(index, count);
        index += count;
        return Write(characters, destination, ref length);
    }

    [SupportedOSPlatform("windows")]
    private static bool Write(
        ReadOnlySpan<char> characters,
        Span<byte> destination,
        ref int length)
    {
        length += StringUtf8.Write(characters, destination[length..], out var isWhole);
        return isWhole;
    }

    [SupportedOSPlatform("windows")]
    private static bool WriteByte(
        byte value,
        Span<byte> destination,
        ref int length)
    {
        if (length >= destination.Length)
        {
            return false;
        }

        destination[length++] = value;
        return true;
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetCommandLineW")]
    private static unsafe partial char* GetCommandLine();
}
