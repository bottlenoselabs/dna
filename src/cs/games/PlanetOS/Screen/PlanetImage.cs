// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct PlanetImage
{
    private const float SmallestDistanceBehindSea = 0.001f;

    private readonly Matrix4x4 _planetToScreen;
    private readonly Vector3 _cameraPosition;
    private readonly GpuViewport _area;

    public PlanetImage(
        in Camera camera,
        in Sky sky,
        in GpuViewport area)
    {
        _planetToScreen = camera.GetPlanetToScreen(area.Size, sky);
        _cameraPosition = camera.GetPosition(sky);
        _area = area;
    }

    public Ray GetRay(Vector2 pixel)
    {
        return Ray.CreateFromImage((pixel - _area.Position) / _area.Size, _planetToScreen);
    }

    public bool CanSee(Vector3 point, ReadOnlySpan<Ground> ground)
    {
        var cameraToPoint = point - _cameraPosition;
        var isGroundHit = Surface.TryFindCell(
            new Ray(_cameraPosition, cameraToPoint),
            ground,
            out _,
            out var groundDistance);
        return !isGroundHit || groundDistance >= cameraToPoint.Length();
    }

    public bool TryGetBounds(
        ReadOnlySpan<Vector3> corners,
        out Vector2 topLeft,
        out Vector2 bottomRight)
    {
        topLeft = new Vector2(float.MaxValue);
        bottomRight = new Vector2(float.MinValue);
        var isShown = false;
        foreach (ref readonly var corner in corners)
        {
            var onScreen = Vector4.Transform(new Vector4(corner, 1), _planetToScreen);
            if (onScreen.W <= 0)
            {
                return false;
            }

            var fromMiddle = new Vector2(onScreen.X, -onScreen.Y) / (2 * onScreen.W);
            var pixel = _area.Position + ((fromMiddle + new Vector2(0.5f)) * _area.Size);
            topLeft = Vector2.Min(topLeft, pixel);
            bottomRight = Vector2.Max(bottomRight, pixel);
            isShown |= !IsBehindSea(corner);
        }

        return isShown;
    }

    private bool IsBehindSea(Vector3 point)
    {
        var cameraToPoint = point - _cameraPosition;
        var isSeaHit = new Ray(_cameraPosition, cameraToPoint).TryHit(new Sphere(Vector3.Zero, 1), out var seaDistance);
        return isSeaHit && seaDistance < cameraToPoint.Length() - SmallestDistanceBehindSea;
    }
}
