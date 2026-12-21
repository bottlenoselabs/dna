// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct SeaLevelTemperature
{
    public float OfEvenSteps;
    public float OfOddSteps;

    public readonly float Get(bool isEvenStep)
    {
        return isEvenStep ? OfEvenSteps : OfOddSteps;
    }

    public void SetNext(bool isEvenStep, float value)
    {
        if (isEvenStep)
        {
            OfOddSteps = value;
        }
        else
        {
            OfEvenSteps = value;
        }
    }
}
