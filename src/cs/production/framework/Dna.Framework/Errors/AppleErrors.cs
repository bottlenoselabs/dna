// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class AppleErrors
{
    private const int MaximumMessageLength = 512;

    public static Error Create(
        ErrorCode code,
        ReadOnlySpan<byte> action,
        nint error)
    {
        if (error == 0)
        {
            return new Error(code, action);
        }

        return Create(code, action, Objects.ReadString(ObjectiveC.Send(error, Selectors.LocalizedDescription)));
    }

    public static Error Create(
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
