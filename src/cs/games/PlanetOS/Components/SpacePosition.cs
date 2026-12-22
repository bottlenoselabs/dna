// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct SpacePosition
{
    public Vector3 Now;
    public Vector3 AfterStep;

    public readonly Vector3 GetAt(float fractionOfStep)
    {
        return Vector3.Lerp(Now, AfterStep, fractionOfStep);
    }

    public void MoveTo(Vector3 afterStep)
    {
        Now = AfterStep;
        AfterStep = afterStep;
    }
}
