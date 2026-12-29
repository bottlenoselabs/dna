// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const int ToolbarIndex = 3;

    public static float ToolbarHeight => Sizes.RowHeight + Math.Max(Sizes.Space1 * 2, Sizes.BorderWidth);

    private static float ToolbarItemTop => (ToolbarHeight - Sizes.BorderWidth - Sizes.RowHeight) / 2;

    private static float ToolbarSeparatorHeight => Sizes.Icon;

    public static void BeginToolbar()
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (Ui.IsInLayer)
        {
            Checks.Fail("EditorUi.BeginToolbar was called inside a window: the toolbar goes before or after the windows."u8);
            return;
        }

        ref var bar = ref state.Windows[ToolbarIndex];
        bar.Id = Ui.GetId("#toolbar"u8);
        bar.Position = new Vector2(0, IsBarShown(MenuBarIndex) ? MenuBarHeight : 0);
        bar.Size = new Vector2(Ui.Size.X, ToolbarHeight);
        bar.IsHidden = bar.LastFrame == 0;
        bar.LastFrame = ui.FrameCount;
        BeginWindowLayer(ToolbarIndex, UiLayerLevel.Toolbar);
        UpdateFreeArea();
        var line = new UiRectangle
        {
            Position = bar.Position + new Vector2(0, ToolbarHeight - Sizes.BorderWidth),
            Size = new Vector2(Ui.Size.X, Sizes.BorderWidth)
        };
        Ui.AddRectangle(GetWindowRectangle(bar), Ui.Colors.BackgroundRaised);
        Ui.AddRectangle(line, Ui.Colors.Divider);
        BeginToolbarCenter(bar, Sizes.Space1);
    }

    public static void BeginToolbarLeading()
    {
        ref var state = ref State;
        if (state.WindowIndex != ToolbarIndex || state.IsInToolbarLeading || GetLayout(ref state).LastItem.IsPlaced)
        {
            Checks.Fail("EditorUi.BeginToolbarLeading goes right after EditorUi.BeginToolbar, before the toolbar's other widgets."u8);
            return;
        }

        state.IsInToolbarLeading = true;
        BeginToolbarLayout(state.Windows[ToolbarIndex], Sizes.Space2);
    }

    public static void EndToolbarLeading()
    {
        ref var state = ref State;
        if (state.WindowIndex != ToolbarIndex || !state.IsInToolbarLeading)
        {
            Checks.Fail("EditorUi.EndToolbarLeading was called without an EditorUi.BeginToolbarLeading."u8);
            return;
        }

        state.IsInToolbarLeading = false;
        var leading = EndLayout();
        BeginToolbarCenter(state.Windows[ToolbarIndex], Sizes.Space2 + leading.X + Sizes.Space4);
    }

    public static void EndToolbar()
    {
        ref var state = ref State;
        if (state.WindowIndex != ToolbarIndex)
        {
            Checks.Fail("EditorUi.EndToolbar was called without an EditorUi.BeginToolbar."u8);
            return;
        }

        if (state.IsInToolbarLeading)
        {
            Checks.Fail("EditorUi.EndToolbar was called before EditorUi.EndToolbarLeading."u8);
            EndToolbarLeading();
        }

        state.Windows[ToolbarIndex].ContentSize = EndLayout();
        EndWindowLayer();
    }

    private static void InitializeToolbar()
    {
        var bar = new EditorUiWindow { IsToolbar = true };
        _ = State.Windows.Add(bar);
        State.IsInToolbarLeading = false;
    }

    private static void BeginToolbarCenter(in EditorUiWindow bar, float smallestLeft)
    {
        var left = MathF.Floor((Ui.Size.X - bar.ContentSize.X) / 2);
        BeginToolbarLayout(bar, Math.Max(left, smallestLeft));
    }

    private static void BeginToolbarLayout(in EditorUiWindow bar, float left)
    {
        BeginLayout(
            bar.Position + new Vector2(left, MathF.Floor(ToolbarItemTop)),
            Ui.Size.X - left - Sizes.Space1,
            0);
    }

    private static void ShowToolbarSeparator()
    {
        if (TryPlaceItem(new Vector2(Sizes.BorderWidth, ToolbarSeparatorHeight), out var item))
        {
            Ui.AddRectangle(item, Ui.Colors.Divider);
        }
    }

    private static float GetBarsBottom()
    {
        var menuBarHeight = IsBarShown(MenuBarIndex) ? MenuBarHeight : 0;
        return IsBarShown(ToolbarIndex) ? menuBarHeight + ToolbarHeight : menuBarHeight;
    }

    private static bool IsBarInFrame(int index)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        return !state.Windows.IsEmpty && state.Windows[index].LastFrame == ui.FrameCount;
    }

    private static bool IsBarShown(int index)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        var lastFrame = state.Windows[index].LastFrame;
        return lastFrame != 0 && lastFrame >= ui.FrameCount - 1;
    }
}
