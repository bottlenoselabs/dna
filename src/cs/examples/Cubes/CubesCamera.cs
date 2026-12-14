// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Cubes;

internal static class CubesCamera
{
    private const float FieldOfView = MathF.PI / 4;
    private const float NearDistance = 0.1f;
    private const float FarDistance = 100;

    private static readonly Vector3 Position = new(0, 4, 10);

    public static Matrix4x4 GetWorldToScreen(int width, int height)
    {
        var worldToCamera = Matrix4x4.CreateLookAt(Position, Vector3.Zero, Vector3.UnitY);
        var cameraToScreen = Matrix4x4.CreatePerspectiveFieldOfView(FieldOfView, (float)width / height, NearDistance, FarDistance);
        var nearIsOne = Matrix4x4.Identity;
        nearIsOne.M33 = -1;
        nearIsOne.M43 = 1;
        return worldToCamera * cameraToScreen * nearIsOne;
    }
}
