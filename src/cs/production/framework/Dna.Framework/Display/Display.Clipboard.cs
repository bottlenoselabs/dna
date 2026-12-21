// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.
namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    private const int CopiedCapacity = 4096;

    private static MemoryLock _copiedLock;
    private static StringFixed _copied;
    private static bool _isCopied;

    internal static void Copy(ReadOnlySpan<byte> utf8)
    {
        if (!_copied.IsAlive)
        {
            return;
        }

        var fitting = StringUtf8.FindCharacterStart(utf8, CopiedCapacity);
        _copiedLock.Enter();
        _copied.Clear();
        _ = _copied.Append(utf8[..fitting]);
        _isCopied = true;
        _copiedLock.Exit();
        if (TargetPlatform.IsWindows)
        {
            Win32.WakeWindowThread();
        }
        else if (TargetPlatform.IsMacOS)
        {
            AppKit.WakeMainThread();
        }
    }

    internal static void WriteCopied()
    {
        _copiedLock.Enter();
        if (_isCopied && TargetPlatform.IsWindows)
        {
            Win32.WriteClipboard(_copied.AsUtf8());
        }
        else if (_isCopied && TargetPlatform.IsMacOS)
        {
            AppleClipboard.Write(_copied.AsUtf8());
        }

        _isCopied = false;
        _copiedLock.Exit();
    }
}
