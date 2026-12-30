// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    internal static bool IsGamePathValid(StringSpan path)
    {
        if (path.IsEmpty || path.Length > MaximumPathLength || path.AsUtf8().IndexOfAny((byte)0, (byte)'\\', (byte)':') >= 0)
        {
            return false;
        }

        var rest = path.AsUtf8();
        while (true)
        {
            var end = rest.IndexOf((byte)'/');
            var part = end < 0 ? rest : rest[..end];
            if (part.IsEmpty || part.SequenceEqual("."u8) || part.SequenceEqual(".."u8))
            {
                return false;
            }

            if (end < 0)
            {
                return true;
            }

            rest = rest[(end + 1)..];
        }
    }

    internal static int Join(
        ReadOnlySpan<byte> directory,
        ReadOnlySpan<byte> path,
        bool isWindows,
        Span<byte> destination)
    {
        var skipped = 0;
        var prefix = isWindows ? GetLongPathPrefix(directory, out skipped) : default;
        var directoryPart = directory[skipped..];
        var length = prefix.Length + directoryPart.Length + path.Length;
        if (length > destination.Length)
        {
            return -1;
        }

        prefix.CopyTo(destination);
        directoryPart.CopyTo(destination[prefix.Length..]);
        var written = destination.Slice(prefix.Length + directoryPart.Length, path.Length);
        path.CopyTo(written);
        if (isWindows)
        {
            written.Replace((byte)'/', (byte)'\\');
        }

        return length;
    }

    internal static ReadOnlySpan<byte> GetDirectory(ReadOnlySpan<byte> filePath)
    {
        var end = filePath.LastIndexOfAny((byte)'/', (byte)'\\');
        return end < 0 ? default : filePath[..(end + 1)];
    }

    internal static bool IsDotNetHost(ReadOnlySpan<byte> executablePath)
    {
        var name = executablePath[GetDirectory(executablePath).Length..];
        return name.SequenceEqual("dotnet"u8) || IsSameIgnoringCase(name, "dotnet.exe"u8);
    }

    internal static ReadOnlySpan<byte> GetAppArguments(ReadOnlySpan<byte> rawArguments)
    {
        Span<byte> executable = stackalloc byte[MaximumPathLength];
        var executableLength = ReadExecutablePath(executable);
        if (executableLength <= 0 || !IsDotNetHost(executable[..executableLength]))
        {
            return rawArguments;
        }

        _ = FindAssembly(rawArguments, out var appArguments);
        return appArguments;
    }

    internal static ReadOnlySpan<byte> FindAssembly(ReadOnlySpan<byte> rawArguments, out ReadOnlySpan<byte> appArguments)
    {
        var rest = rawArguments;
        while (!rest.IsEmpty)
        {
            var end = rest.IndexOf((byte)0);
            var argument = end < 0 ? rest : rest[..end];
            rest = end < 0 ? default : rest[(end + 1)..];
            if (argument.Length > 4 && IsSameIgnoringCase(argument[^4..], ".dll"u8))
            {
                appArguments = rest;
                return argument;
            }
        }

        appArguments = default;
        return default;
    }

    private static ReadOnlySpan<byte> GetLongPathPrefix(ReadOnlySpan<byte> directory, out int skipped)
    {
        skipped = 0;
        if (directory.StartsWith(@"\\?\"u8))
        {
            return default;
        }

        if (directory.StartsWith(@"\\"u8))
        {
            skipped = 2;
            return @"\\?\UNC\"u8;
        }

        var hasDrive = directory.Length >= 3 && IsLetter(directory[0]) && directory[1] == ':' && directory[2] == '\\';
        return hasDrive ? @"\\?\"u8 : default;
    }

    private static bool IsSameIgnoringCase(ReadOnlySpan<byte> text, ReadOnlySpan<byte> lowerCase)
    {
        if (text.Length != lowerCase.Length)
        {
            return false;
        }

        for (var i = 0; i < text.Length; i++)
        {
            if (ToLowerCase(text[i]) != lowerCase[i])
            {
                return false;
            }
        }

        return true;
    }

    internal static byte ToLowerCase(byte character)
    {
        return IsLetter(character) ? (byte)(character | 0x20) : character;
    }

    private static bool IsLetter(byte character)
    {
        return (uint)((character | 0x20) - 'a') < 26;
    }

    internal static int WriteGamePath(
        StringSpan path,
        Span<byte> destination,
        out Error error)
    {
        error = default;
        if (!IsGamePathValid(path))
        {
            error = Error.Create(ErrorCode.NotParsed, "'{0}' isn't a path in the game's folder: it has to use / between its parts, without ., .., \\, : or a / at its start or end."u8, path);
            return -1;
        }

        if (TargetPlatform.IsBrowser)
        {
            path.AsUtf8().CopyTo(destination);
            return path.Length;
        }

        Span<byte> executable = stackalloc byte[MaximumPathLength];
        var executableLength = ReadExecutablePath(executable);
        if (executableLength <= 0)
        {
            error = new Error(ErrorCode.NativeFunctionFailed, "The operating system didn't say where the game's executable is."u8);
            return -1;
        }

        var directory = GetDirectory(executable[..executableLength]);
        Span<byte> arguments = stackalloc byte[Process.MaximumArgumentsLength];
        if (IsDotNetHost(executable[..executableLength]))
        {
            var argumentsLength = Process.ReadArguments(arguments);
            directory = GetDirectory(FindAssembly(arguments[..Math.Max(argumentsLength, 0)], out _));
        }

        var length = Join(directory, path.AsUtf8(), TargetPlatform.IsWindows, destination);
        if (length < 0)
        {
            error = Error.Create(ErrorCode.OutOfRange, "The path of '{0}' in the game's folder is longer than {1} bytes."u8, path, MaximumPathLength);
        }

        return length;
    }

    internal static int ReadExecutablePath(Span<byte> destination)
    {
        if (TargetPlatform.IsMacOS)
        {
            return ReadExecutablePathOnMacOS(destination);
        }

        if (TargetPlatform.IsLinux)
        {
            return ReadExecutablePathOnLinux(destination);
        }

        return TargetPlatform.IsWindows ? ReadExecutablePathOnWindows(destination) : -1;
    }
}
