// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal partial struct DirectoryNames
{
    public const int MaximumNameLength = 1024;

    private nint _directory;
    private FoundFile _found;
    private bool _isFoundRead;

    public static void Open(ReadOnlySpan<byte> systemPath, out DirectoryNames names)
    {
        names = default;
        if (TargetPlatform.IsWindows)
        {
            names.OpenOnWindows(systemPath);
        }
        else if (TargetPlatform.IsUnix)
        {
            names.OpenOnUnix(systemPath);
        }
    }

    public bool TryRead(Span<byte> name, out int length)
    {
        length = 0;
        if (_directory == 0)
        {
            return false;
        }

        if (TargetPlatform.IsWindows)
        {
            return TryReadOnWindows(name, out length);
        }

        return TargetPlatform.IsUnix && TryReadOnUnix(name, out length);
    }

    public void Close()
    {
        if (_directory == 0)
        {
            return;
        }

        if (TargetPlatform.IsWindows)
        {
            CloseOnWindows();
        }
        else if (TargetPlatform.IsUnix)
        {
            CloseOnUnix();
        }

        _directory = 0;
    }
}
