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

    public static bool IsInitialized => !Shared.State.IsEmpty && Shared.StateLayoutHash == EditorUiState.LayoutHash;

    public static bool IsReady => IsInitialized && State.FrameCount == Ui.State.FrameCount;

    internal static ref EditorUiState State => ref Shared.State.AsSpan<EditorUiState>()[0];

    private static ref EditorUiShared Shared => ref Plugin.GetSharedState<EditorUiShared>("EditorUi"u8);

    private static ref readonly UiSettings Sizes => ref Ui.FrameSettings;

    public static Result Initialize()
    {
        Shutdown();
        ref var shared = ref Shared;
        shared.State = Memory.Allocator.Allocate<EditorUiState>(1);
        shared.Text = StringBounded.Create(Memory.Allocator, TextCapacity);
        shared.NumberText = StringBounded.Create(Memory.Allocator, NumberTextCapacity);
        shared.ShownText = StringBounded.Create(Memory.Allocator, ShownTextCapacity);
        shared.AutocompleteText = StringBounded.Create(Memory.Allocator, ShownTextCapacity);
        shared.TableLabels = StringBounded.Create(Memory.Allocator, TableLabelsCapacity);
        if (shared.State.IsEmpty || !shared.Text.IsAlive || !shared.NumberText.IsAlive || !shared.ShownText.IsAlive || !shared.AutocompleteText.IsAlive || !shared.TableLabels.IsAlive)
        {
            Shutdown();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the in-game editor's widgets."u8);
        }

        shared.State.Bytes.Clear();
        shared.StateLayoutHash = EditorUiState.LayoutHash;
        ref var state = ref State;
        state.Text = shared.Text;
        state.NumberText = shared.NumberText;
        state.ShownText = shared.ShownText;
        state.AutocompleteText = shared.AutocompleteText;
        state.TableLabels = shared.TableLabels;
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
        ref var shared = ref Shared;
        shared.Text.Destroy();
        shared.NumberText.Destroy();
        shared.ShownText.Destroy();
        shared.AutocompleteText.Destroy();
        shared.TableLabels.Destroy();
        Memory.Allocator.Free(shared.State);
        shared = default;
    }

    public static void BeginFrame()
    {
        if (!IsInitialized)
        {
            return;
        }

        ref var state = ref State;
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
