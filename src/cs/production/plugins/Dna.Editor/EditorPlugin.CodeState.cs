// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int FramesBetweenCodeStateReads = 30;

    private static ReadOnlySpan<byte> CodeStatePath => "CodeState.txt"u8;

    private static void ReadCodeStateNowAndThen()
    {
        if (!State.WatchCode.Program.IsAlive || State.WatchCode.IsBuilding || State.WatchCode.IsStopping)
        {
            ForgetCodeState();
            State.FramesUntilCodeStateRead = 0;
            return;
        }

        if (State.FramesUntilCodeStateRead > 0)
        {
            State.FramesUntilCodeStateRead--;
            return;
        }

        State.FramesUntilCodeStateRead = FramesBetweenCodeStateReads;
        ReadCodeState();
    }

    private static void ReadCodeState()
    {
        if (!Files.Exists(FileFolder.Game, CodeStatePath))
        {
            ForgetCodeState();
            return;
        }

        var file = Files.Open(FileFolder.Game, CodeStatePath);
        var read = file.ReadAll(Memory.Allocator, out var text);
        file.Close();
        if (read.IsError)
        {
            return;
        }

        ReadOnlySpan<byte> errors = text.Bytes;
        var codeState = ParseCodeState(TakeUntil((byte)'\n', ref errors));
        if (codeState == CodeState.Building || text.Bytes.SequenceEqual(State.CodeErrors.Bytes))
        {
            State.CodeState = codeState;
            Memory.Allocator.Free(text);
            return;
        }

        ForgetCodeState();
        State.CodeState = codeState;
        if (codeState != CodeState.Failed)
        {
            Memory.Allocator.Free(text);
            return;
        }

        State.CodeErrors = text;
        while (!errors.IsEmpty)
        {
            _ = TakeUntil((byte)'\n', ref errors);
            State.CodeErrorCount++;
        }
    }

    private static void ForgetCodeState()
    {
        State.CodeState = CodeState.Ready;
        Memory.Allocator.Free(State.CodeErrors);
        State.CodeErrors = default;
        State.CodeErrorCount = 0;
        State.OpenCodeError = 0;
    }

    private static CodeState ParseCodeState(ReadOnlySpan<byte> text)
    {
        if (text.SequenceEqual("Building"u8))
        {
            return CodeState.Building;
        }

        if (text.SequenceEqual("Failed"u8))
        {
            return CodeState.Failed;
        }

        return text.SequenceEqual("Unchanged"u8) ? CodeState.Unchanged : CodeState.Ready;
    }

    private static void ShowCodeState()
    {
        ref readonly var colors = ref Ui.Settings.Colors;
        switch (State.CodeState)
        {
            case CodeState.Building:
                ShowAtToolbarsEnd("Building code"u8, UiIcon.Refresh, colors.TextMuted);
                break;
            case CodeState.Failed:
                ShowAtToolbarsEnd("Code failed"u8, UiIcon.Error, colors.Error);
                break;
            case CodeState.Unchanged:
                ShowAtToolbarsEnd("No change: may need a full build"u8, UiIcon.Warning, colors.Warning);
                break;
            case CodeState.Ready:
            default:
                break;
        }
    }

    private static void ShowAtToolbarsEnd(
        ReadOnlySpan<byte> text,
        UiIcon icon,
        Vector4 iconColor)
    {
        ref readonly var settings = ref Ui.Settings;
        var textSize = Ui.MeasureText(text);
        var middle = EditorUi.MenuBarHeight + (EditorUi.ToolbarHeight / 2);
        var textLeft = Ui.Size.X - settings.Space3 - textSize.X;
        var textPosition = new Vector2(MathF.Floor(textLeft), MathF.Floor(middle - (textSize.Y / 2)));
        var iconRectangle = new UiRectangle
        {
            Position = new Vector2(textPosition.X - settings.Space1 - settings.Icon, MathF.Floor(middle - (settings.Icon / 2))),
            Size = new Vector2(settings.Icon)
        };
        Ui.AddIcon(iconRectangle, icon, iconColor);
        Ui.AddText(textPosition, text, settings.Colors.Text);
    }
}
