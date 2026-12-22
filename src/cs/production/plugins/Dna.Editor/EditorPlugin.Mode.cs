// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const float ModeOutlineWidth = 2;

    private static bool _isEditing;
    private static bool _isTappingAlt;

    public static bool HasInput => _isEditing;

    private static void Hide()
    {
        _isShown = false;
        SetEditing(false);
    }

    private static void SetEditing(bool isEditing)
    {
        _isEditing = isEditing;
        _isTappingAlt = false;
    }

    private static bool HandleModeEvent(in InputEvent inputEvent)
    {
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown when inputEvent.Key == Key.Escape && _isEditing:
                if (!Ui.HandleEvent(inputEvent))
                {
                    SetEditing(false);
                }

                return true;
            case InputEventType.KeyDown:
                _isTappingAlt = inputEvent.Key == Key.LeftAlt;
                return false;
            case InputEventType.KeyUp when inputEvent.Key == Key.LeftAlt && _isTappingAlt:
                SetEditing(!_isEditing);
                return false;
            case InputEventType.MouseButtonDown:
            case InputEventType.MouseWheel:
            case InputEventType.FocusLost:
                _isTappingAlt = false;
                return false;
            default:
                return false;
        }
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
