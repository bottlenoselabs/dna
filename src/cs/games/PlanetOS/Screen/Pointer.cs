// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Pointer
{
    private Vector2 _position;
    private bool _isOnGame;

    public void Handle(in InputEvent inputEvent, bool isForUi)
    {
        if (inputEvent.Type == InputEventType.MouseMove)
        {
            _position = inputEvent.MousePosition;
            _isOnGame = !isForUi;
        }
    }

    public readonly bool TryGetPlace(in GpuViewport gameArea, out Vector2 fractionOfArea)
    {
        fractionOfArea = (_position - gameArea.Position) / gameArea.Size;
        var isInArea = fractionOfArea.X is >= 0 and < 1 && fractionOfArea.Y is >= 0 and < 1;
        return _isOnGame && isInArea;
    }
}
