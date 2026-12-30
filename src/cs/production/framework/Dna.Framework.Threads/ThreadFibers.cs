// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class ThreadFibers
{
    public const int SmallestStackBytes = 16 * 1024;

    public static bool IsSupported => TargetPlatform.IsZeroCSharp && !TargetPlatform.IsBrowser;

    public static nint Create(
        Span<byte> stack,
        delegate* unmanaged<nint, void> function)
    {
        if (stack.Length < SmallestStackBytes)
        {
            Checks.Fail("The stack of a fiber is too small."u8);
            return 0;
        }

        if (TargetPlatform.IsBrowser || !TargetPlatform.IsZeroCSharp)
        {
            return 0;
        }

        unsafe
        {
            var bottom = (byte*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(stack));
            return ZeroCSharp.CreateFiber(bottom + stack.Length, bottom, function, 0);
        }
    }

    public static void Switch(
        ref nint saved,
        nint resumed)
    {
        if (TargetPlatform.IsZeroCSharp && !TargetPlatform.IsBrowser)
        {
            unsafe
            {
                ZeroCSharp.SwitchFiber((nint*)Unsafe.AsPointer(ref saved), resumed);
            }
        }
    }
}
