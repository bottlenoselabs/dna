// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal struct EditorUiLayout
{
    public EditorUiItem LastItem;
    public UiRectangle CapturedFrame;
    public Vector2 ContentTopLeft;
    public Vector2 ContentMax;
    public Vector2 Cursor;
    public float ContentWidth;
    public float ItemSpacingY;
    public float Indent;
    public float PreviousItemRight;
    public float LineTop;
    public float LineBottom;
    public float FormLabelWidth;
    public float CardTop;
    public float ContentRightOutsideCard;
    public int PanelCount;
    public int TreeDepth;
    public bool IsSameLine;
    public bool IsInForm;
    public bool IsInCard;
    public bool IsRowFull;
}
