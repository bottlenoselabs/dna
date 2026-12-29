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
                    _copied = Memory.GetSharedState<DisplayCopiedState>("Display"u8, out _);
                }

                return ref *_copied;
            }
        }
    }

    public static void Copy(StringSpan text)
    {
        ref var copied = ref Copied;
        var utf8 = text.AsUtf8();
        var fitting = Utf8.FindCharacterStart(utf8, DisplayCopiedText.SizeBytes);
        copied.Lock.Enter();
        utf8[..fitting].CopyTo(copied.Text);
        copied.TextLength = fitting;
        Volatile.Write(ref copied.IsCopied, true);
        copied.Lock.Exit();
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
