// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal struct Light
{
    private static readonly TimeSpan ShortestTime = TimeSpan.FromSeconds(0.15);

    private bool _isHeld;
    private TimeSpan _endTime;

    public readonly bool IsOn(TimeSpan time)
    {
        return _isHeld || time < _endTime;
    }

    public void Press(TimeSpan time)
    {
        _isHeld = true;
        _endTime = time + ShortestTime;
    }

    public void Release()
    {
        _isHeld = false;
    }
}
