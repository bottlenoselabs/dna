// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class Objects
{
    private const nint Utf8Encoding = 4;
    private const int MaximumMessageLength = 512;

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
        unsafe
        {
            var text = (byte*)ObjectiveC.Send(instance, Selectors.Utf8String);
            return text == null ? default : MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text);
        }
    }

    public static Error ToError(
        ErrorCode code,
        ReadOnlySpan<byte> action,
        nint error)
    {
        if (error == 0)
        {
            return new Error(code, action);
        }

        return CreateError(code, action, ReadString(ObjectiveC.Send(error, Selectors.LocalizedDescription)));
    }

    public static Error CreateError(
        ErrorCode code,
        ReadOnlySpan<byte> action,
        ReadOnlySpan<byte> description)
    {
        Span<byte> message = stackalloc byte[MaximumMessageLength];
        var separator = ": "u8;
        var length = Math.Min(action.Length, message.Length);
        action[..length].CopyTo(message);
        var separatorLength = Math.Min(separator.Length, message.Length - length);
        separator[..separatorLength].CopyTo(message[length..]);
        length += separatorLength;
        var descriptionLength = Math.Min(description.Length, message.Length - length);
        description[..descriptionLength].CopyTo(message[length..]);
        length += descriptionLength;
        return new Error(code, message[..length]);
    }
}
