// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Sprite;

internal struct SpriteControls
{
    private bool _isLeftHeld;
    private bool _isRightHeld;
    private bool _isUpHeld;
    private bool _isDownHeld;

    public readonly Vector2 Direction
    {
        get
        {
            var right = (_isRightHeld ? 1 : 0) - (_isLeftHeld ? 1 : 0);
            var down = (_isDownHeld ? 1 : 0) - (_isUpHeld ? 1 : 0);
            var direction = new Vector2(right, down);
            return direction == Vector2.Zero ? direction : Vector2.Normalize(direction);
        }
    }

    public void Handle(in InputEvent inputEvent)
    {
        if (inputEvent.Type is not (InputEventType.KeyDown or InputEventType.KeyUp))
        {
            return;
        }

        var isHeld = inputEvent.Type == InputEventType.KeyDown;
        switch (inputEvent.Key)
        {
            case Key.A or Key.LeftArrow:
                _isLeftHeld = isHeld;
                break;
            case Key.D or Key.RightArrow:
                _isRightHeld = isHeld;
                break;
            case Key.W or Key.UpArrow:
                _isUpHeld = isHeld;
                break;
            case Key.S or Key.DownArrow:
                _isDownHeld = isHeld;
                break;
            default:
                break;
        }
    }
}
