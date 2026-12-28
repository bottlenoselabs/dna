// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const float ModeOutlineWidth = 2;

    public static bool HasInput => State.IsEditing;

    private static void Hide()
    {
        State.IsShown = false;
        State.IsEditing = false;
    }

    private static bool HandleModeEvent(in InputEvent inputEvent)
    {
        var isSwitch = inputEvent.Key == Key.Grave || (inputEvent.Key == Key.Escape && State.IsEditing);
        if (inputEvent.Type != InputEventType.KeyDown || !isSwitch)
        {
            return false;
        }

        if (!Ui.HandleEvent(inputEvent))
        {
            State.IsEditing = !State.IsEditing;
        }

        return true;
    }

    private static bool HandlePluginsEvent(in InputEvent inputEvent, bool isUsed)
    {
        if (!State.IsEditing)
        {
            return false;
        }

        _ = State.Plugins.HandleEvent(inputEvent, isUsed || Ui.HandleEvent(inputEvent));
        return true;
    }

    private static void ShowMode()
    {
        if (!State.IsEditing)
        {
            return;
        }

        var gameArea = Ui.FreeArea;
        var outline = new UiRectangle
        {
            Position = gameArea.Position / Ui.Scale,
            Size = gameArea.Size / Ui.Scale
        };
        var options = new UiRectangleOptions
        {
            BorderWidth = ModeOutlineWidth,
            BorderColor = Ui.Settings.Colors.Accent
        };
        Ui.AddRectangle(outline, Vector4.Zero, options);
    }
}
