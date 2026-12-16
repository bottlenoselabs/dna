// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class GameFolder
{
    public static Result<File> Open(ReadOnlySpan<byte> path)
    {
        Span<byte> systemPath = stackalloc byte[File.MaximumPathLength];
        var length = WriteSystemPath(path, systemPath, out var error);
        if (length < 0)
        {
            return new Result<File>(error);
        }

        return File.Open(systemPath[..length]);
    }

    public static Result ReadAll(
        ReadOnlySpan<byte> path,
        MemoryAllocator allocator,
        out MemoryBlock block)
    {
        block = default;
        Span<byte> systemPath = stackalloc byte[File.MaximumPathLength];
        var length = WriteSystemPath(path, systemPath, out var error);
        if (length < 0)
        {
            return Result.FromError(error);
        }

        return File.ReadAll(systemPath[..length], allocator, out block);
    }

    internal static bool IsPathValid(ReadOnlySpan<byte> path)
    {
        if (path.IsEmpty || path.Length > File.MaximumPathLength || path.IndexOfAny((byte)0, (byte)'\\', (byte)':') >= 0)
        {
            return false;
        }

        var rest = path;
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
        ReadOnlySpan<byte> folder,
        ReadOnlySpan<byte> path,
        bool isWindows,
        Span<byte> destination)
    {
        var skipped = 0;
        var prefix = isWindows ? GetLongPathPrefix(folder, out skipped) : default;
        var folderPart = folder[skipped..];
        var length = prefix.Length + folderPart.Length + path.Length;
        if (length > destination.Length)
        {
            return -1;
        }

        prefix.CopyTo(destination);
        folderPart.CopyTo(destination[prefix.Length..]);
        var written = destination.Slice(prefix.Length + folderPart.Length, path.Length);
        path.CopyTo(written);
        if (isWindows)
        {
            written.Replace((byte)'/', (byte)'\\');
        }

        return length;
    }

    internal static ReadOnlySpan<byte> GetFolder(ReadOnlySpan<byte> filePath)
    {
        var end = filePath.LastIndexOfAny((byte)'/', (byte)'\\');
        return end < 0 ? default : filePath[..(end + 1)];
    }

    internal static bool IsDotNetHost(ReadOnlySpan<byte> executablePath)
    {
        var name = executablePath[GetFolder(executablePath).Length..];
        return name.SequenceEqual("dotnet"u8) || IsSameIgnoringCase(name, "dotnet.exe"u8);
    }

    internal static ReadOnlySpan<byte> FindAssembly(ReadOnlySpan<byte> arguments)
    {
        while (!arguments.IsEmpty)
        {
            var end = arguments.IndexOf((byte)0);
            var argument = end < 0 ? arguments : arguments[..end];
            if (argument.Length > 4 && IsSameIgnoringCase(argument[^4..], ".dll"u8))
            {
                return argument;
            }

            arguments = end < 0 ? default : arguments[(end + 1)..];
        }

        return default;
    }

    private static ReadOnlySpan<byte> GetLongPathPrefix(ReadOnlySpan<byte> folder, out int skipped)
    {
        skipped = 0;
        if (folder.StartsWith(@"\\?\"u8))
        {
            return default;
        }

        if (folder.StartsWith(@"\\"u8))
        {
            skipped = 2;
            return @"\\?\UNC\"u8;
        }

        var hasDrive = folder.Length >= 3 && IsLetter(folder[0]) && folder[1] == ':' && folder[2] == '\\';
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
            var character = IsLetter(text[i]) ? (byte)(text[i] | 0x20) : text[i];
            if (character != lowerCase[i])
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsLetter(byte character)
    {
        return (uint)((character | 0x20) - 'a') < 26;
    }

    private static int WriteSystemPath(
        ReadOnlySpan<byte> path,
        Span<byte> destination,
        out Error error)
    {
        error = default;
        if (!IsPathValid(path))
        {
            error = Error.Create(ErrorCode.NotParsed, "'{0}' isn't a path in the game's folder: it has to use / between its parts, without ., .., \\, : or a / at its start or end."u8, path);
            return -1;
        }

        Span<byte> executable = stackalloc byte[File.MaximumPathLength];
        var executableLength = ReadExecutablePath(executable);
        if (executableLength <= 0)
        {
            error = new Error(ErrorCode.NativeFunctionFailed, "The operating system didn't say where the game's executable is."u8);
            return -1;
        }

        var folder = GetFolder(executable[..executableLength]);
        Span<byte> arguments = stackalloc byte[CommandLine.MaximumLength];
        if (IsDotNetHost(executable[..executableLength]))
        {
            var argumentsLength = CommandLine.Read(arguments);
            folder = GetFolder(FindAssembly(arguments[..Math.Max(argumentsLength, 0)]));
        }

        var length = Join(folder, path, OperatingSystem.IsWindows(), destination);
        if (length < 0)
        {
            error = Error.Create(ErrorCode.OutOfRange, "The path of '{0}' in the game's folder is longer than {1} bytes."u8, path, File.MaximumPathLength);
        }

        return length;
    }

    private static int ReadExecutablePath(Span<byte> destination)
    {
        if (OperatingSystem.IsMacOS())
        {
            return ReadExecutablePathOnMacOS(destination);
        }

        if (OperatingSystem.IsLinux())
        {
            return ReadExecutablePathOnLinux(destination);
        }

        return OperatingSystem.IsWindows() ? ReadExecutablePathOnWindows(destination) : -1;
    }
}
