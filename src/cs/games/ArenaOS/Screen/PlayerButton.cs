// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct PlayerButton
{
    private bool _isHeld;
    private bool _isPressedSinceStep;

    public readonly bool IsDown => _isHeld || _isPressedSinceStep;

    public void Set(bool isHeld)
    {
        _isHeld = isHeld;
        _isPressedSinceStep |= isHeld;
    }

    public void EndStep()
    {
        _isPressedSinceStep = false;
    }
}
