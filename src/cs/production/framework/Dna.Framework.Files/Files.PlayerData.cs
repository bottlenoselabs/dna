// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    private static FilesSharedState* _sharedState;

    internal static bool IsPlayerDataKept
    {
        get => SharedState.IsPlayerDataKept;
        set => SharedState.IsPlayerDataKept = value;
    }

    internal static bool IsSafeMode
    {
        get => SharedState.IsSafeMode;
        set => SharedState.IsSafeMode = value;
    }

    private static ref FilesSharedState SharedState
    {
        get
        {
            unsafe
            {
                if (_sharedState == null)
                {
                    _sharedState = Memory.GetSharedState<FilesSharedState>("Files"u8, out _);
                }

                return ref *_sharedState;
            }
        }
    }

    internal static Result SetGameId(StringSpan id)
    {
        if (!IsGameIdValid(id))
        {
            return Error.Create(ErrorCode.NotParsed, "A game needs an id of 1 to {0} characters, such as my-studio.my-game: a to z, 0 to 9, and between them ., - and _. It can't be '{1}'."u8, StringInline.MaximumLength, id);
        }

        SharedState.GameId = new StringInline(id);
        return Result.Success;
    }

    internal static bool IsGameIdValid(StringSpan id)
    {
        var utf8 = id.AsUtf8();
        if (utf8.IsEmpty || utf8.Length > StringInline.MaximumLength || !IsLowerCaseOrDigit(utf8[0]) || !IsLowerCaseOrDigit(utf8[^1]))
        {
            return false;
        }

        foreach (var character in utf8)
        {
            if (!IsLowerCaseOrDigit(character) && character is not ((byte)'.' or (byte)'-' or (byte)'_'))
            {
                return false;
            }
        }

        return true;
    }

    internal static int WritePlayerDataPath(
        StringSpan path,
        Span<byte> destination,
        out Error error)
    {
        error = default;
        if (!IsGamePathValid(path))
        {
            error = Error.Create(ErrorCode.NotParsed, "'{0}' isn't a path in the player's folder: it has to use / between its parts, without ., .., \\, : or a / at its start or end."u8, path);
            return -1;
        }

        var id = SharedState.GameId;
        if (id.IsEmpty)
        {
            error = Error.Create(ErrorCode.NotInitialized, "The player's folder of '{0}' has no name: App.Run gives it the game's id."u8, path);
            return -1;
        }

        Span<byte> directory = stackalloc byte[MaximumPathLength];
        var directoryLength = WritePlayerDataDirectory(id.AsUtf8(), directory);
        if (directoryLength < 0)
        {
            error = new Error(ErrorCode.NativeFunctionFailed, "The operating system didn't say where the player's folder is."u8);
            return -1;
        }

        var length = Join(directory[..directoryLength], path.AsUtf8(), TargetPlatform.IsWindows, destination);
        if (length < 0)
        {
            error = Error.Create(ErrorCode.OutOfRange, "The path of '{0}' in the player's folder is longer than {1} bytes."u8, path, MaximumPathLength);
        }

        return length;
    }

    private static int WritePlayerDataDirectory(ReadOnlySpan<byte> id, Span<byte> destination)
    {
        if (TargetPlatform.IsMacOS)
        {
            return WritePlayerDataDirectoryOnMacOS(id, destination);
        }

        if (TargetPlatform.IsLinux)
        {
            return WritePlayerDataDirectoryOnLinux(id, destination);
        }

        if (TargetPlatform.IsWindows)
        {
            return WritePlayerDataDirectoryOnWindows(id, destination);
        }

        return TargetPlatform.IsBrowser ? WritePlayerDataDirectoryInBrowser(id, destination) : -1;
    }

    private static int WriteDirectory(
        ReadOnlySpan<byte> parent,
        ReadOnlySpan<byte> middle,
        ReadOnlySpan<byte> id,
        Span<byte> destination)
    {
        var length = parent.Length + middle.Length + id.Length + 1;
        if (length > destination.Length)
        {
            return -1;
        }

        parent.CopyTo(destination);
        middle.CopyTo(destination[parent.Length..]);
        id.CopyTo(destination[(parent.Length + middle.Length)..]);
        destination[length - 1] = TargetPlatform.IsWindows ? (byte)'\\' : (byte)'/';
        return length;
    }

    private static void CreateDirectoryOf(ReadOnlySpan<byte> systemPath)
    {
        var directory = GetDirectory(systemPath);
        if (directory.Length <= 1 || CreateDirectory(directory[..^1]))
        {
            return;
        }

        CreateDirectoryOf(directory[..^1]);
        _ = CreateDirectory(directory[..^1]);
    }

    private static bool IsLowerCaseOrDigit(byte character)
    {
        return character is (>= (byte)'a' and <= (byte)'z') or (>= (byte)'0' and <= (byte)'9');
    }
}
