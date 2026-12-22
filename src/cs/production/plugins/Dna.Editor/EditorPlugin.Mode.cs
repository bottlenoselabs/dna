// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const float ModeOutlineWidth = 2;

    private static bool _isEditing;

    public static bool HasInput => _isEditing;

    private static void Hide()
    {
        _isShown = false;
        _isEditing = false;
    }

    private static bool HandleModeEvent(in InputEvent inputEvent)
    {
        var isSwitch = inputEvent.Key == Key.Grave || (inputEvent.Key == Key.Escape && _isEditing);
        if (inputEvent.Type != InputEventType.KeyDown || !isSwitch)
        {
            return false;
        }

        if (!Ui.HandleEvent(inputEvent))
        {
            _isEditing = !_isEditing;
        }

        return true;
    }

    private static void ShowMode()
    {
        if (!_isEditing)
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
