// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static class Selectors
{
    public static readonly nint Alloc = ObjectiveC.Selector("alloc"u8);

    public static readonly nint New = ObjectiveC.Selector("new"u8);

    public static readonly nint Release = ObjectiveC.Selector("release"u8);

    public static readonly nint Retain = ObjectiveC.Selector("retain"u8);

    public static readonly nint Utf8String = ObjectiveC.Selector("UTF8String"u8);

    public static readonly nint LocalizedDescription = ObjectiveC.Selector("localizedDescription"u8);

    public static readonly nint InitWithBytesLengthEncoding = ObjectiveC.Selector("initWithBytes:length:encoding:"u8);

    public static readonly nint SharedApplication = ObjectiveC.Selector("sharedApplication"u8);

    public static readonly nint SetActivationPolicy = ObjectiveC.Selector("setActivationPolicy:"u8);

    public static readonly nint SetMainMenu = ObjectiveC.Selector("setMainMenu:"u8);

    public static readonly nint AddItem = ObjectiveC.Selector("addItem:"u8);

    public static readonly nint SetSubmenu = ObjectiveC.Selector("setSubmenu:"u8);

    public static readonly nint AddItemWithTitleActionKeyEquivalent = ObjectiveC.Selector("addItemWithTitle:action:keyEquivalent:"u8);

    public static readonly nint SetKeyEquivalentModifierMask = ObjectiveC.Selector("setKeyEquivalentModifierMask:"u8);

    public static readonly nint ToggleFullScreen = ObjectiveC.Selector("toggleFullScreen:"u8);

    public static readonly nint WindowWillEnterFullScreen = ObjectiveC.Selector("windowWillEnterFullScreen:"u8);

    public static readonly nint WindowDidEnterFullScreen = ObjectiveC.Selector("windowDidEnterFullScreen:"u8);

    public static readonly nint WindowDidFailToEnterFullScreen = ObjectiveC.Selector("windowDidFailToEnterFullScreen:"u8);

    public static readonly nint WindowWillExitFullScreen = ObjectiveC.Selector("windowWillExitFullScreen:"u8);

    public static readonly nint WindowDidExitFullScreen = ObjectiveC.Selector("windowDidExitFullScreen:"u8);

    public static readonly nint WindowDidFailToExitFullScreen = ObjectiveC.Selector("windowDidFailToExitFullScreen:"u8);

    public static readonly nint Terminate = ObjectiveC.Selector("terminate:"u8);

    public static readonly nint FinishLaunching = ObjectiveC.Selector("finishLaunching"u8);

    public static readonly nint SetDelegate = ObjectiveC.Selector("setDelegate:"u8);

    public static readonly nint Activate = ObjectiveC.Selector("activate"u8);

    public static readonly nint NextEventMatchingMaskUntilDateInModeDequeue = ObjectiveC.Selector("nextEventMatchingMask:untilDate:inMode:dequeue:"u8);

    public static readonly nint SendEvent = ObjectiveC.Selector("sendEvent:"u8);

    public static readonly nint UpdateWindows = ObjectiveC.Selector("updateWindows"u8);

    public static readonly nint DistantPast = ObjectiveC.Selector("distantPast"u8);

    public static readonly nint InitWithContentRectStyleMaskBackingDefer = ObjectiveC.Selector("initWithContentRect:styleMask:backing:defer:"u8);

    public static readonly nint SetReleasedWhenClosed = ObjectiveC.Selector("setReleasedWhenClosed:"u8);

    public static readonly nint SetTitle = ObjectiveC.Selector("setTitle:"u8);

    public static readonly nint SetTabbingMode = ObjectiveC.Selector("setTabbingMode:"u8);

    public static readonly nint ContentView = ObjectiveC.Selector("contentView"u8);

    public static readonly nint SetLayer = ObjectiveC.Selector("setLayer:"u8);

    public static readonly nint SetWantsLayer = ObjectiveC.Selector("setWantsLayer:"u8);

    public static readonly nint BackingScaleFactor = ObjectiveC.Selector("backingScaleFactor"u8);

    public static readonly nint Screen = ObjectiveC.Selector("screen"u8);

    public static readonly nint MaximumFramesPerSecond = ObjectiveC.Selector("maximumFramesPerSecond"u8);

    public static readonly nint WindowDidChangeScreen = ObjectiveC.Selector("windowDidChangeScreen:"u8);

    public static readonly nint SetContentsScale = ObjectiveC.Selector("setContentsScale:"u8);

    public static readonly nint Center = ObjectiveC.Selector("center"u8);

    public static readonly nint MakeKeyAndOrderFront = ObjectiveC.Selector("makeKeyAndOrderFront:"u8);

    public static readonly nint OrderFrontRegardless = ObjectiveC.Selector("orderFrontRegardless"u8);

    public static readonly nint Close = ObjectiveC.Selector("close"u8);

    public static readonly nint Frame = ObjectiveC.Selector("frame"u8);

    public static readonly nint Layer = ObjectiveC.Selector("layer"u8);

    public static readonly nint WindowShouldClose = ObjectiveC.Selector("windowShouldClose:"u8);

    public static readonly nint WindowDidResize = ObjectiveC.Selector("windowDidResize:"u8);

    public static readonly nint ApplicationShouldTerminate = ObjectiveC.Selector("applicationShouldTerminate:"u8);

    public static readonly nint ApplicationDidChangeScreenParameters = ObjectiveC.Selector("applicationDidChangeScreenParameters:"u8);

    public static readonly nint OcclusionState = ObjectiveC.Selector("occlusionState"u8);

    public static readonly nint ProcessInfo = ObjectiveC.Selector("processInfo"u8);

    public static readonly nint BeginActivityWithOptionsReason = ObjectiveC.Selector("beginActivityWithOptions:reason:"u8);

    public static readonly nint EndActivity = ObjectiveC.Selector("endActivity:"u8);

    public static readonly nint WindowDidChangeOcclusionState = ObjectiveC.Selector("windowDidChangeOcclusionState:"u8);

    public static readonly nint WindowDidChangeBackingProperties = ObjectiveC.Selector("windowDidChangeBackingProperties:"u8);

    public static readonly nint DistantFuture = ObjectiveC.Selector("distantFuture"u8);

    public static readonly nint OtherEventWithType = ObjectiveC.Selector("otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:"u8);

    public static readonly nint PostEventAtStart = ObjectiveC.Selector("postEvent:atStart:"u8);

    public static readonly nint Type = ObjectiveC.Selector("type"u8);

    public static readonly nint Window = ObjectiveC.Selector("window"u8);

    public static readonly nint IsKeyWindow = ObjectiveC.Selector("isKeyWindow"u8);

    public static readonly nint IsARepeat = ObjectiveC.Selector("isARepeat"u8);

    public static readonly nint ModifierFlags = ObjectiveC.Selector("modifierFlags"u8);

    public static readonly nint KeyCode = ObjectiveC.Selector("keyCode"u8);

    public static readonly nint ButtonNumber = ObjectiveC.Selector("buttonNumber"u8);

    public static readonly nint MouseLocationOutsideOfEventStream = ObjectiveC.Selector("mouseLocationOutsideOfEventStream"u8);

    public static readonly nint CoreGraphicsEvent = ObjectiveC.Selector("CGEvent"u8);

    public static readonly nint LocationInWindow = ObjectiveC.Selector("locationInWindow"u8);

    public static readonly nint DeltaX = ObjectiveC.Selector("deltaX"u8);

    public static readonly nint DeltaY = ObjectiveC.Selector("deltaY"u8);

    public static readonly nint ScrollingDeltaX = ObjectiveC.Selector("scrollingDeltaX"u8);

    public static readonly nint ScrollingDeltaY = ObjectiveC.Selector("scrollingDeltaY"u8);

    public static readonly nint HasPreciseScrollingDeltas = ObjectiveC.Selector("hasPreciseScrollingDeltas"u8);

    public static readonly nint SetAcceptsMouseMovedEvents = ObjectiveC.Selector("setAcceptsMouseMovedEvents:"u8);

    public static readonly nint WindowDidResignKey = ObjectiveC.Selector("windowDidResignKey:"u8);

    public static readonly nint WindowDidEndLiveResize = ObjectiveC.Selector("windowDidEndLiveResize:"u8);

    public static readonly nint InitWithFrame = ObjectiveC.Selector("initWithFrame:"u8);

    public static readonly nint SetContentView = ObjectiveC.Selector("setContentView:"u8);

    public static readonly nint MakeFirstResponder = ObjectiveC.Selector("makeFirstResponder:"u8);

    public static readonly nint InterpretKeyEvents = ObjectiveC.Selector("interpretKeyEvents:"u8);

    public static readonly nint ArrayWithObject = ObjectiveC.Selector("arrayWithObject:"u8);

    public static readonly nint Array = ObjectiveC.Selector("array"u8);

    public static readonly nint IsKindOfClass = ObjectiveC.Selector("isKindOfClass:"u8);

    public static readonly nint String = ObjectiveC.Selector("string"u8);

    public static readonly nint InsertTextReplacementRange = ObjectiveC.Selector("insertText:replacementRange:"u8);

    public static readonly nint DoCommandBySelector = ObjectiveC.Selector("doCommandBySelector:"u8);

    public static readonly nint SetMarkedTextSelectedRangeReplacementRange = ObjectiveC.Selector("setMarkedText:selectedRange:replacementRange:"u8);

    public static readonly nint UnmarkText = ObjectiveC.Selector("unmarkText"u8);

    public static readonly nint SelectedRange = ObjectiveC.Selector("selectedRange"u8);

    public static readonly nint MarkedRange = ObjectiveC.Selector("markedRange"u8);

    public static readonly nint HasMarkedText = ObjectiveC.Selector("hasMarkedText"u8);

    public static readonly nint AttributedSubstringForProposedRangeActualRange = ObjectiveC.Selector("attributedSubstringForProposedRange:actualRange:"u8);

    public static readonly nint ValidAttributesForMarkedText = ObjectiveC.Selector("validAttributesForMarkedText"u8);

    public static readonly nint FirstRectForCharacterRangeActualRange = ObjectiveC.Selector("firstRectForCharacterRange:actualRange:"u8);

    public static readonly nint CharacterIndexForPoint = ObjectiveC.Selector("characterIndexForPoint:"u8);

    public static readonly nint AcceptsFirstResponder = ObjectiveC.Selector("acceptsFirstResponder"u8);

    public static readonly nint CharactersIgnoringModifiers = ObjectiveC.Selector("charactersIgnoringModifiers"u8);

    public static readonly nint GeneralPasteboard = ObjectiveC.Selector("generalPasteboard"u8);

    public static readonly nint ClearContents = ObjectiveC.Selector("clearContents"u8);

    public static readonly nint SetStringForType = ObjectiveC.Selector("setString:forType:"u8);

    public static readonly nint SetCollectionBehavior = ObjectiveC.Selector("setCollectionBehavior:"u8);

    public static readonly nint StringForType = ObjectiveC.Selector("stringForType:"u8);
}
