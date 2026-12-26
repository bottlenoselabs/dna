// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal partial struct DirectoryNames
{
    private const int NameOffsetOnMacOS = 21;
    private const int NameOffsetOnLinux = 19;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private void OpenOnUnix(ReadOnlySpan<byte> path)
    {
        Span<byte> terminated = stackalloc byte[Files.MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                _directory = Unix.OpenDirectory(pathBytes);
            }
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private readonly bool TryReadOnUnix(Span<byte> name, out int length)
    {
        length = 0;
        unsafe
        {
            var entry = Unix.ReadDirectory(_directory);
            if (entry == null)
            {
                return false;
            }

            var nameOffset = TargetPlatform.IsMacOS ? NameOffsetOnMacOS : NameOffsetOnLinux;
            var found = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(entry + nameOffset);
            length = Utf8.Write(found, name, out _);
            return true;
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private readonly void CloseOnUnix()
    {
        _ = Unix.CloseDirectory(_directory);
    }
}
