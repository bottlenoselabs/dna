// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static class AppleClipboard
{
    private static ReadOnlySpan<byte> PlainTextType => "public.utf8-plain-text"u8;

    public static void Write(ReadOnlySpan<byte> utf8)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var pasteboard = ObjectiveC.Send(ObjectiveC.Class("NSPasteboard"u8), Selectors.GeneralPasteboard);
        _ = ObjectiveC.Send(pasteboard, Selectors.ClearContents);
        var text = Objects.CreateString(utf8);
        var type = Objects.CreateString(PlainTextType);
        _ = ObjectiveC.SendByte(pasteboard, Selectors.SetStringForType, text, type);
        Objects.Release(type);
        Objects.Release(text);
        ObjectiveC.PopAutoreleasePool(pool);
    }

    public static ReadOnlySpan<byte> Read()
    {
        var pasteboard = ObjectiveC.Send(ObjectiveC.Class("NSPasteboard"u8), Selectors.GeneralPasteboard);
        var type = Objects.CreateString(PlainTextType);
        var text = ObjectiveC.Send(pasteboard, Selectors.StringForType, type);
        Objects.Release(type);
        return text == 0 ? default : Objects.ReadString(text);
    }
}
