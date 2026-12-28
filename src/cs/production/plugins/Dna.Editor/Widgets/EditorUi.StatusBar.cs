// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const int StatusBarIndex = 4;

    public static float StatusBarHeight => Sizes.RowHeight + Sizes.BorderWidth;

    public static void BeginStatusBar()
    {
        ref var state = ref State;
        if (Ui.IsInLayer)
        {
            Checks.Fail("EditorUi.BeginStatusBar was called inside a window: the status bar goes before or after the windows."u8);
            return;
        }

        ref var bar = ref state.Windows[StatusBarIndex];
        bar.Id = Ui.GetId("#status bar"u8);
        bar.Position = new Vector2(0, Ui.Size.Y - StatusBarHeight);
        bar.Size = new Vector2(Ui.Size.X, StatusBarHeight);
        bar.LastFrame = Ui.State.FrameCount;
        BeginWindowLayer(StatusBarIndex, UiLayerLevel.Toolbar);
        UpdateFreeArea();
        var line = new UiRectangle
        {
            Position = bar.Position,
            Size = new Vector2(bar.Size.X, Sizes.BorderWidth)
        };
        Ui.AddRectangle(GetWindowRectangle(bar), Ui.Colors.BackgroundPanel);
        Ui.AddRectangle(line, Ui.Colors.Divider);
        BeginLayout(
            bar.Position + new Vector2(Sizes.Space1, Sizes.BorderWidth),
            bar.Size.X - (Sizes.Space1 * 2),
            0);
    }

    public static void EndStatusBar()
    {
        ref var state = ref State;
        if (state.WindowIndex != StatusBarIndex)
        {
            Checks.Fail("EditorUi.EndStatusBar was called without an EditorUi.BeginStatusBar."u8);
            return;
        }

        _ = EndLayout();
        EndWindowLayer();
    }

    private static void InitializeStatusBar()
    {
        _ = State.Windows.Add(default);
    }
}
