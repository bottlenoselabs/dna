// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class AppleTextView
{
    private static readonly nuint NotFound = unchecked((nuint)long.MaxValue);

    public static nint Create(CGRect frame)
    {
        var viewClass = ObjectiveC.Class("DnaTextView"u8);
        if (viewClass == 0)
        {
            viewClass = DefineClass();
        }

        var allocated = ObjectiveC.Send(viewClass, Selectors.Alloc);
        return ObjectiveC.Send(allocated, Selectors.InitWithFrame, frame);
    }

    public static void InterpretKeyEvent(nint view, nint keyEvent)
    {
        var events = ObjectiveC.Send(ObjectiveC.Class("NSArray"u8), Selectors.ArrayWithObject, keyEvent);
        ObjectiveC.SendVoid(view, Selectors.InterpretKeyEvents, events);
    }

    private static nint DefineClass()
    {
        var viewClass = ObjectiveC.DefineClass(ObjectiveC.Class("NSView"u8), "DnaTextView"u8);
        _ = ObjectiveC.AddProtocol(viewClass, ObjectiveC.Protocol("NSTextInputClient"u8));
        ObjectiveC.AddMethod(viewClass, Selectors.AcceptsFirstResponder, (delegate* unmanaged<nint, nint, byte>)&AcceptsFirstResponder, "B@:"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.InsertTextReplacementRange, (delegate* unmanaged<nint, nint, nint, NSRange, void>)&InsertText, "v@:@{_NSRange=QQ}"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.DoCommandBySelector, (delegate* unmanaged<nint, nint, nint, void>)&DoCommand, "v@::"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.SetMarkedTextSelectedRangeReplacementRange, (delegate* unmanaged<nint, nint, nint, NSRange, NSRange, void>)&SetMarkedText, "v@:@{_NSRange=QQ}{_NSRange=QQ}"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.UnmarkText, (delegate* unmanaged<nint, nint, void>)&UnmarkText, "v@:"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.SelectedRange, (delegate* unmanaged<nint, nint, NSRange>)&GetNoRange, "{_NSRange=QQ}@:"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.MarkedRange, (delegate* unmanaged<nint, nint, NSRange>)&GetNoRange, "{_NSRange=QQ}@:"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.HasMarkedText, (delegate* unmanaged<nint, nint, byte>)&HasMarkedText, "B@:"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.AttributedSubstringForProposedRangeActualRange, (delegate* unmanaged<nint, nint, NSRange, NSRange*, nint>)&GetAttributedSubstring, "@@:{_NSRange=QQ}^{_NSRange=QQ}"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.ValidAttributesForMarkedText, (delegate* unmanaged<nint, nint, nint>)&GetValidAttributes, "@@:"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.FirstRectForCharacterRangeActualRange, (delegate* unmanaged<nint, nint, NSRange, NSRange*, CGRect>)&GetFirstRectangle, "{CGRect={CGPoint=dd}{CGSize=dd}}@:{_NSRange=QQ}^{_NSRange=QQ}"u8);
        ObjectiveC.AddMethod(viewClass, Selectors.CharacterIndexForPoint, (delegate* unmanaged<nint, nint, CGPoint, nuint>)&GetCharacterIndex, "Q@:{CGPoint=dd}"u8);
        ObjectiveC.RegisterClass(viewClass);
        return viewClass;
    }

    [UnmanagedCallersOnly]
    private static byte AcceptsFirstResponder(nint instance, nint selector)
    {
        return 1;
    }

    [UnmanagedCallersOnly]
    private static void InsertText(
        nint instance,
        nint selector,
        nint text,
        NSRange replacementRange)
    {
        var attributedStringClass = ObjectiveC.Class("NSAttributedString"u8);
        var isAttributed = ObjectiveC.SendByte(text, Selectors.IsKindOfClass, attributedStringClass) != 0;
        var utf8 = Objects.ReadString(isAttributed ? ObjectiveC.Send(text, Selectors.String) : text);
        var index = 0;
        while (index < utf8.Length)
        {
            var character = StringUtf8.ReadCodePoint(utf8[index..], out var consumed);
            index += consumed;
            if (Input.IsTypedCharacter(character))
            {
                Input.TypeCharacter(character);
            }
        }
    }

    [UnmanagedCallersOnly]
    private static void DoCommand(
        nint instance,
        nint selector,
        nint command)
    {
    }

    [UnmanagedCallersOnly]
    private static void SetMarkedText(
        nint instance,
        nint selector,
        nint text,
        NSRange selectedRange,
        NSRange replacementRange)
    {
    }

    [UnmanagedCallersOnly]
    private static void UnmarkText(nint instance, nint selector)
    {
    }

    [UnmanagedCallersOnly]
    private static NSRange GetNoRange(nint instance, nint selector)
    {
        return new NSRange { Location = NotFound };
    }

    [UnmanagedCallersOnly]
    private static byte HasMarkedText(nint instance, nint selector)
    {
        return 0;
    }

    [UnmanagedCallersOnly]
    private static nint GetAttributedSubstring(
        nint instance,
        nint selector,
        NSRange range,
        NSRange* actualRange)
    {
        return 0;
    }

    [UnmanagedCallersOnly]
    private static nint GetValidAttributes(nint instance, nint selector)
    {
        return ObjectiveC.Send(ObjectiveC.Class("NSArray"u8), Selectors.Array);
    }

    [UnmanagedCallersOnly]
    private static CGRect GetFirstRectangle(
        nint instance,
        nint selector,
        NSRange range,
        NSRange* actualRange)
    {
        return default;
    }

    [UnmanagedCallersOnly]
    private static nuint GetCharacterIndex(
        nint instance,
        nint selector,
        CGPoint point)
    {
        return NotFound;
    }
}
