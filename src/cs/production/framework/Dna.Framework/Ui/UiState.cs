// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct UiState
{
    public GpuHeap Heap;
    public GpuRenderPipeline Pipeline;
    public ArrayFixed<UiRectangle> Clips;
    public ArrayFixed<UiQuad> ScreenQuads;
    public ArrayFixed<UiQuad> WindowQuads;
    public Vector2 ScreenSize;
    public float Scale;
    public long FrameCount;
    public bool IsFullLogged;
    public bool ConvertsToLinear;
    public Vector2 MousePixels;
    public Vector2 MousePosition;
    public Vector2 MouseMovement;
    public bool IsMouseDown;
    public bool IsPressedSoon;
    public bool IsReleasedSoon;
    public bool IsPressed;
    public bool IsReleased;
    public float WheelSoon;
    public float Wheel;
    public uint HeldId;
    public ArrayFixed<uint> Ids;
    public ArrayFixed<UiWindow> Windows;
    public int WindowIndex;
    public int TopOrder;
    public uint WindowUnderMouseId;
    public ArrayFixed<UiHeader> Headers;
    public StringFixed Text;
    public Vector2 ContentTopLeft;
    public Vector2 ContentMax;
    public Vector2 Cursor;
    public float ContentWidth;
    public float Indent;
    public float PreviousItemRight;
    public float LineTop;
    public float LineBottom;
    public bool IsSameLine;
    public UiFontState Font;
    public UiIconAtlasState Icons;
}
