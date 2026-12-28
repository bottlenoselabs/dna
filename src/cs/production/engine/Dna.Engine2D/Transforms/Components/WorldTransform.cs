// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct WorldTransform
{
    public Matrix3x2 Matrix;
    public int Depth;
    public float CameraShare;
    public bool IsHidden;

    [NotState]
    internal bool IsLastKept;

    [NotState]
    internal uint RunNumber;

    [NotState]
    internal Matrix3x2 LastMatrix;

    internal readonly bool IsPlacedByTheGame => RunNumber == 0;

    public readonly Matrix3x2 GetDrawnMatrix(float stepFraction)
    {
        return IsPlacedByTheGame ? Matrix : (LastMatrix * (1 - stepFraction)) + (Matrix * stepFraction);
    }
}
