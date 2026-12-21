// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    public const float ToolbarHeight = 32;

    private const int ToolbarIndex = 3;
    private const float ToolbarItemTop = (ToolbarHeight - UiSizes.BorderWidth - UiSizes.RowHeight) / 2;
    private const float ToolbarSeparatorHeight = UiSizes.Icon;

    public static GpuViewport FreeArea
    {
        get
        {
            ref var state = ref State;
            var menuBarHeight = IsBarInFrame(MenuBarIndex) ? MenuBarHeight : 0;
            var toolbarHeight = IsBarInFrame(ToolbarIndex) ? ToolbarHeight : 0;
            var lowestTop = Math.Max(state.ScreenSize.Y - 1, 0);
            var top = Math.Min((menuBarHeight + toolbarHeight) * state.Scale, lowestTop);
            var topLeft = new Vector2(0, top);
            return new GpuViewport
            {
                Position = topLeft,
                Size = state.ScreenSize - topLeft
            };
        }
    }

    public static void BeginToolbar()
    {
        ref var state = ref State;
        if (state.WindowIndex >= 0)
        {
            Checks.Fail("Ui.BeginToolbar was called inside a window: the toolbar goes before or after the windows."u8);
            return;
        }

        ref var bar = ref state.Windows[ToolbarIndex];
        bar.Id = GetId("#toolbar"u8);
        bar.Position = new Vector2(0, IsBarShown(MenuBarIndex) ? MenuBarHeight : 0);
        bar.Size = new Vector2(Size.X, ToolbarHeight);
        bar.IsHidden = bar.LastFrame == 0;
        bar.LastFrame = state.FrameCount;
        state.WindowIndex = ToolbarIndex;
        StartQuadRun(ToolbarIndex);
        PushHash(bar.Id);
        var line = new UiRectangle
        {
            Position = bar.Position + new Vector2(0, ToolbarHeight - UiSizes.BorderWidth),
            Size = new Vector2(Size.X, UiSizes.BorderWidth)
        };
        AddRectangle(GetWindowRectangle(bar), UiColors.BackgroundRaised);
        AddRectangle(line, UiColors.Divider);
        var left = Math.Max(MathF.Floor((Size.X - bar.ContentSize.X) / 2), UiSizes.Space1);
        BeginLayout(
            bar.Position + new Vector2(left, MathF.Floor(ToolbarItemTop)),
            Size.X - left - UiSizes.Space1,
            0);
    }

    public static void EndToolbar()
    {
        ref var state = ref State;
        if (state.WindowIndex != ToolbarIndex)
        {
            Checks.Fail("Ui.EndToolbar was called without a Ui.BeginToolbar."u8);
            return;
        }

        state.Windows[ToolbarIndex].ContentSize = EndLayout();
        state.Ids.RemoveAt(state.Ids.Count - 1);
        EndWindowQuads();
    }

    private static void InitializeToolbar()
    {
        var bar = new UiWindow
        {
            IsToolbar = true,
            Order = -1
        };
        _ = State.Windows.Add(bar);
    }

    private static void ShowToolbarSeparator()
    {
        if (TryPlaceItem(new Vector2(UiSizes.BorderWidth, ToolbarSeparatorHeight), out var item))
        {
            AddRectangle(item, UiColors.Divider);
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
        return state.Windows.IsAlive && state.Windows[index].LastFrame == state.FrameCount;
    }

    private static bool IsBarShown(int index)
    {
        ref var state = ref State;
        var lastFrame = state.Windows[index].LastFrame;
        return lastFrame != 0 && lastFrame >= state.FrameCount - 1;
    }
}
