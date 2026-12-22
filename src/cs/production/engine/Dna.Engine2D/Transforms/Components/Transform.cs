// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct Transform
{
    public Matrix3x2 Matrix;
    public int Depth;
    public float CameraShare;

    public static Transform Identity => new() { Matrix = Matrix3x2.Identity };

    public static Transform Create(Vector2 position)
    {
        return new Transform { Matrix = Matrix3x2.CreateTranslation(position) };
    }

    public static Transform Create(
        Vector2 position,
        float angle,
        float scale)
    {
        var (sin, cos) = Maths.SinCos(angle);
        return new Transform
        {
            Matrix = new Matrix3x2(
                cos * scale,
                sin * scale,
                -sin * scale,
                cos * scale,
                position.X,
                position.Y)
        };
    }
}
