// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

[PublicAPI]
public static partial class EditorUi
{
    private const float ControlFocusOffset = 1;
    private const float RowFocusOffset = -2;
    private const float ThumbFocusOffset = 2;
    private const int TextCapacity = 256;
    private const int ShownTextCapacity = 256;

    public static bool IsInitialized => State.Text.IsAlive;

    public static bool IsReady => IsInitialized && State.FrameCount == Ui.State.FrameCount;

    internal static ref EditorUiState State => ref Plugin.GetSharedState<EditorUiState>("EditorUi"u8);

    private static ref readonly UiSettings Sizes => ref Ui.FrameSettings;

    public static Result Initialize()
    {
        Shutdown();
        ref var state = ref State;
        state.Text = StringFixed.Create(Memory.Allocator, TextCapacity);
        state.NumberText = StringFixed.Create(Memory.Allocator, NumberTextCapacity);
        state.ShownText = StringFixed.Create(Memory.Allocator, ShownTextCapacity);
        state.AutocompleteText = StringFixed.Create(Memory.Allocator, ShownTextCapacity);
        state.TableLabels = StringFixed.Create(Memory.Allocator, TableLabelsCapacity);
        if (!state.Text.IsAlive || !state.NumberText.IsAlive || !state.ShownText.IsAlive || !state.AutocompleteText.IsAlive || !state.TableLabels.IsAlive)
        {
            Shutdown();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the in-game editor's widgets."u8);
        }

        state.WindowIndex = -1;
        InitializePopups();
        InitializeMenuBar();
        InitializeDialogs();
        InitializeToolbar();
        InitializeStatusBar();
        return Result.Success;
    }

    public static void Shutdown()
    {
        ref var state = ref State;
        state.Text.Destroy();
        state.NumberText.Destroy();
        state.ShownText.Destroy();
        state.AutocompleteText.Destroy();
        state.TableLabels.Destroy();
        state = default;
    }

    public static void BeginFrame()
    {
        ref var state = ref State;
        if (!IsInitialized)
        {
            return;
        }

        state.FrameCount = Ui.State.FrameCount;
        state.WindowIndex = -1;
        state.NumberTextId = state.IsNumberTextShown ? state.NumberTextId : 0;
        state.IsNumberTextShown = false;
        state.WheelListBoxId = state.WheelListBoxIdSoon;
        state.WheelListBoxIdSoon = 0;
        state.IsHighlightedChosen = false;
        state.LastDockSizes = state.DockSizes;
        state.DockSizes = default;
        state.DockBodies = default;
        state.MovedWindowId = 0;
        BeginPopups(ref state);
        BeginDialogs(ref state);
    }
}
