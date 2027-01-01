// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct SpritePlace
{
    private readonly Vector2 _middle;
    private readonly Vector2 _acrossWidth;
    private readonly Vector2 _upHeight;

    public SpritePlace(
        in WorldTransform worldTransform,
        in Sprite sprite,
        Vector2 cameraPosition,
        float stepFraction)
    {
        var matrix = worldTransform.GetDrawnMatrix(stepFraction);
        _middle = matrix.Translation + (cameraPosition * worldTransform.CameraShare);
        _acrossWidth = new Vector2(matrix.M11, matrix.M12) * sprite.Size.X;
        _upHeight = new Vector2(matrix.M21, matrix.M22) * sprite.Size.Y;
    }

    public Aabb Bounds => Aabb.Create(_middle, (Vector2.Abs(_acrossWidth) + Vector2.Abs(_upHeight)) / 2);

    public bool Contains(Vector2 position)
    {
        var middleToPosition = position - _middle;
        var area = GetSignedArea(_acrossWidth, _upHeight);
        if (area == 0)
        {
            return false;
        }

        const float half = 0.5f;
        var shareAcross = GetSignedArea(middleToPosition, _upHeight) / area;
        var shareUp = GetSignedArea(_acrossWidth, middleToPosition) / area;
        return Math.Abs(shareAcross) <= half && Math.Abs(shareUp) <= half;
    }

    private static float GetSignedArea(Vector2 across, Vector2 up)
    {
        return (across.X * up.Y) - (across.Y * up.X);
    }
}
