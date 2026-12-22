// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    private static DisplayCopiedState* _copied;

    internal static ref DisplayCopiedState Copied
    {
        get
        {
            unsafe
            {
                if (_copied == null)
                {
                    _copied = Memory.GetPluginState<DisplayCopiedState>("Display"u8, out _);
                }

                return ref *_copied;
            }
        }
    }

    internal static void Copy(ReadOnlySpan<byte> utf8)
    {
        ref var copied = ref Copied;
        var fitting = StringUtf8.FindCharacterStart(utf8, DisplayCopiedText.SizeBytes);
        copied.Lock.Enter();
        utf8[..fitting].CopyTo(copied.Text);
        copied.TextLength = fitting;
        Volatile.Write(ref copied.IsCopied, true);
        copied.Lock.Exit();
    }

    internal static void WakeToWriteCopied()
    {
        if (!Volatile.Read(ref Copied.IsCopied))
        {
            return;
        }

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
        ref var copied = ref Copied;
        copied.Lock.Enter();
        if (copied.IsCopied)
        {
            var text = ((ReadOnlySpan<byte>)copied.Text)[..copied.TextLength];
            if (TargetPlatform.IsWindows)
            {
                Win32.WriteClipboard(text);
            }
            else if (TargetPlatform.IsMacOS)
            {
                AppleClipboard.Write(text);
            }
        }

        copied.IsCopied = false;
        copied.Lock.Exit();
    }
}
