// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct UiState
{
    public long FrameCount;
    public TimeSpan Time;
    public TimeSpan ElapsedTime;
    public Vector2 MousePixels;
    public Vector2 MousePosition;
    public Vector2 MouseMovement;
    public Vector2 LastPressPixels;
    public bool IsMouseDown;
    public uint ButtonsPressedOnUi;
    public bool IsPressed;
    public bool IsReleased;
    public bool IsRightPressed;
    public bool IsDoublePressed;
    public float Wheel;
    public bool IsLeftShiftDown;
    public bool IsRightShiftDown;
    public bool IsLeftAltDown;
    public bool IsRightAltDown;
    public UiKeys Keys;
    public uint HeldId;
    public uint FocusedId;
    public UiNeighbors Focusable;
    public bool IsFocusMoved;
    public bool IsNextFocused;
    public UiFocusArrows FocusArrows;
    public UiTabChange TabChange;
    public uint FocusLayerId;
    public uint LayerUnderMouseId;
    public uint ContextMenuKeyId;
    public uint TextFieldId;
    public uint CommandFieldId;
    public uint MultilineFieldId;
    public bool HasCommandText;
    public bool IsTypingCancelled;
    public bool IsMotionReduced;
    public StringBounded Typed;

    internal ArrayBoundedInline<UiRectangle, UiClips> Clips;
    internal ShapeBatch Shapes;
    internal GpuSampler Sampler;
    internal ArrayBoundedInline<UiShapeRun, UiShapeRuns> ShapeRuns;
    internal UiSettings Settings;
    internal UiSettings FrameSettings;
    internal Vector2 ScreenSize;
    internal float Scale;
    internal GpuViewport FreeArea;
    internal bool IsFullLogged;
    internal bool ConvertsToLinear;
    internal int PressCountSoon;
    internal uint NearPressesSoon;
    internal bool IsReleasedSoon;
    internal bool IsRightPressedSoon;
    internal TimeSpan LastPressTime;
    internal bool IsFirstOfTwoPressed;
    internal float WheelSoon;
    internal UiWanted Wanted;
    internal Key FocusKey;
    internal bool IsFocusMovedSoon;
    internal UiKeys KeysSoon;
    internal UiTabChange TabChangeSoon;
    internal uint ContextMenuKeyIdSoon;
    internal StringBounded TypedSoon;
    internal int LastGamepad;
    internal UiGamepadKeys GamepadKeys;
    internal bool IsRepeatIgnored;
    internal bool IsWaitingForControl;
    internal InputControl PressedControl;
    internal InputControl PressedControlSoon;
    internal bool IsLeftControlDown;
    internal bool IsRightControlDown;
    internal bool IsLeftSuperDown;
    internal bool IsRightSuperDown;
    internal ArrayBoundedInline<uint, UiIds> Ids;
    internal ArrayBoundedInline<UiLayer, UiLayers> Layers;
    internal int LayerIndex;
    internal int TopOrder;
    internal bool IsModal;
    internal UiLayerLevel ModalLevel;
    internal uint ReturnFocusId;
    internal float SafeAreaPercent;
    internal HashMapBounded<HashKey<uint>, Vector2> WidgetStates;
    internal StringBounded Text;
    internal UiFontState Font;
    internal UiIconAtlasState Icons;
}
