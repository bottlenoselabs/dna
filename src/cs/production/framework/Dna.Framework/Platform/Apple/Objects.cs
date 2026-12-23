// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class Objects
{
    private const nint Utf8Encoding = 4;

    public static nint New(ReadOnlySpan<byte> className)
    {
        return ObjectiveC.Send(ObjectiveC.Class(className), Selectors.New);
    }

    public static nint Retain(nint instance)
    {
        return ObjectiveC.Send(instance, Selectors.Retain);
    }

    public static void Release(nint instance)
    {
        if (instance != 0)
        {
            ObjectiveC.SendVoid(instance, Selectors.Release);
        }
    }

    public static nint CreateString(ReadOnlySpan<byte> text)
    {
        var allocated = ObjectiveC.Send(ObjectiveC.Class("NSString"u8), Selectors.Alloc);
        fixed (byte* textPointer = text)
        {
            return ObjectiveC.Send(allocated, Selectors.InitWithBytesLengthEncoding, (nint)textPointer, text.Length, Utf8Encoding);
        }
    }

    public static ReadOnlySpan<byte> ReadString(nint instance)
    {
        var text = (byte*)ObjectiveC.Send(instance, Selectors.Utf8String);
        unsafe
        {
            return text == null ? default : MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text);
        }
    }
}
