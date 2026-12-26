// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal partial struct DirectoryNames
{
    private const nint InvalidHandle = -1;

    [SupportedOSPlatform("windows")]
    private void OpenOnWindows(ReadOnlySpan<byte> path)
    {
        Span<char> text = stackalloc char[Files.MaximumPathLength + 3];
        var length = Utf16.Write(path, text, out _);
        text[length] = '\\';
        text[length + 1] = '*';
        text[length + 2] = '\0';
        fixed (char* start = text)
        fixed (FoundFile* found = &_found)
        {
            unsafe
            {
                _directory = Kernel32.FindFirstFile(start, found);
            }
        }

        if (_directory == InvalidHandle)
        {
            _directory = 0;
        }
    }

    [SupportedOSPlatform("windows")]
    private bool TryReadOnWindows(Span<byte> name, out int length)
    {
        length = 0;
        fixed (FoundFile* found = &_found)
        {
            unsafe
            {
                if (_isFoundRead && Kernel32.FindNextFile(_directory, found) == 0)
                {
                    return false;
                }
            }
        }

        _isFoundRead = true;
        ReadOnlySpan<char> text = _found.Name;
        var end = text.IndexOf('\0');
        length = Utf8.Write(end < 0 ? text : text[..end], name, out _);
        return true;
    }

    [SupportedOSPlatform("windows")]
    private readonly void CloseOnWindows()
    {
        _ = Kernel32.CloseFind(_directory);
    }
}
