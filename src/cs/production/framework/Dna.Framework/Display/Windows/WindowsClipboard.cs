// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("windows")]
internal static class WindowsClipboard
{
    public const uint UnicodeTextFormat = 13;

    private const uint MoveableMemory = 0x0002;

    public static void Write(nint window, ReadOnlySpan<byte> utf8)
    {
        var bytes = (nuint)((utf8.Length + 1) * sizeof(char));
        var memory = Kernel32.AllocateGlobalMemory(MoveableMemory, bytes);
        if (memory == 0)
        {
            return;
        }

        unsafe
        {
            var text = new Span<char>((void*)Kernel32.LockGlobalMemory(memory), utf8.Length + 1);
            var length = Utf16.Write(utf8, text[..^1], out _);
            text[length] = '\0';
        }

        _ = Kernel32.UnlockGlobalMemory(memory);
        var isGiven = false;
        if (User32.OpenClipboard(window) != 0)
        {
            _ = User32.EmptyClipboard();
            isGiven = User32.SetClipboardData(UnicodeTextFormat, memory) != 0;
            _ = User32.CloseClipboard();
        }

        if (!isGiven)
        {
            _ = Kernel32.FreeGlobalMemory(memory);
        }
    }
}
