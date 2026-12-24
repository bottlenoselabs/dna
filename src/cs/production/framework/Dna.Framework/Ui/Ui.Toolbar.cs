// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int ToolbarIndex = 3;

    public static float ToolbarHeight => Sizes.RowHeight + Math.Max(Sizes.Space1 * 2, Sizes.BorderWidth);

    private static float ToolbarItemTop => (ToolbarHeight - Sizes.BorderWidth - Sizes.RowHeight) / 2;

    private static float ToolbarSeparatorHeight => Sizes.Icon;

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
            Position = bar.Position + new Vector2(0, ToolbarHeight - Sizes.BorderWidth),
            Size = new Vector2(Size.X, Sizes.BorderWidth)
        };
        AddRectangle(GetWindowRectangle(bar), Colors.BackgroundRaised);
        AddRectangle(line, Colors.Divider);
        var left = Math.Max(MathF.Floor((Size.X - bar.ContentSize.X) / 2), Sizes.Space1);
        BeginLayout(
            bar.Position + new Vector2(left, MathF.Floor(ToolbarItemTop)),
            Size.X - left - Sizes.Space1,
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
        if (TryPlaceItem(new Vector2(Sizes.BorderWidth, ToolbarSeparatorHeight), out var item))
        {
            AddRectangle(item, Colors.Divider);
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
        return !state.Windows.IsEmpty && state.Windows[index].LastFrame == state.FrameCount;
    }

    private static bool IsBarShown(int index)
    {
        ref var state = ref State;
        var lastFrame = state.Windows[index].LastFrame;
        return lastFrame != 0 && lastFrame >= state.FrameCount - 1;
    }
}
