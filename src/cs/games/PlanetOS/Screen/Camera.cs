// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Camera
{
    private const float FieldOfView = MathF.PI / 4;
    private const float NearDistance = 0.05f;
    private const float FarDistance = 2000;
    private const float ClosestDistance = 1.2f;
    private const float FarthestDistanceOfModels = 2;
    private const float FarthestDistance = 500;
    private const float LetsGoDistance = 6;
    private const float StartsAimingAtSunDistance = 20;
    private const float AimsAtSunDistance = 200;
    private const float ZoomPerNotch = 0.9f;

    private float _turn;
    private float _tilt;
    private float _distance;
    private bool _isDragging;

    public Camera()
    {
        _tilt = 0.4f;
        _distance = 3;
    }

    public readonly float OrbitOpacity => Math.Clamp((_distance - LetsGoDistance) / (StartsAimingAtSunDistance - LetsGoDistance), 0, 1) / 2;

    public readonly bool AreModelsSeen => _distance <= FarthestDistanceOfModels;

    public readonly bool IsDragging => _isDragging;

    private readonly bool TurnsWithPlanet => _distance <= LetsGoDistance;

    public readonly Vector3 GetLookingAt(float spin)
    {
        return Vector3.Transform(Vector3.UnitZ, Quaternion.Inverse(GetRotation(spin)));
    }

    public readonly Vector3 GetPosition(in Sky sky)
    {
        return GetAim(sky) + (GetLookingAt(sky.Spin) * _distance);
    }

    public void Handle(
        in InputEvent inputEvent,
        float imageHeight,
        float spin)
    {
        switch (inputEvent.Type)
        {
            case InputEventType.MouseButtonDown when inputEvent.MouseButton == MouseButton.Left:
                _isDragging = true;
                break;
            case InputEventType.MouseButtonUp when inputEvent.MouseButton == MouseButton.Left:
                _isDragging = false;
                break;
            case InputEventType.MouseMove when _isDragging:
                Turn(inputEvent.MouseMovement, imageHeight);
                break;
            case InputEventType.MouseWheel:
                Zoom(inputEvent.MouseWheel.Y, spin);
                break;
        }
    }

    public void LetGo()
    {
        _isDragging = false;
    }

    public void LookAt(Vector3 direction)
    {
        _distance = ClosestDistance;
        _turn = Maths.Atan2(-direction.X, direction.Z);
        _tilt = Maths.Asin(Math.Clamp(direction.Y, -1, 1));
    }

    public readonly Matrix4x4 GetPlanetToScreen(Vector2 imageSize, in Sky sky)
    {
        var planetToCamera = Matrix4x4.CreateTranslation(-GetAim(sky)) * Matrix4x4.CreateFromQuaternion(GetRotation(sky.Spin)) * Matrix4x4.CreateTranslation(0, 0, -_distance);
        var cameraToScreen = Matrix4x4.CreatePerspectiveFieldOfView(FieldOfView, imageSize.X / imageSize.Y, FarDistance, NearDistance);
        return planetToCamera * cameraToScreen;
    }

    private readonly Quaternion GetRotation(float spin)
    {
        var turnOverPlanet = TurnsWithPlanet ? _turn : _turn - spin;
        return Quaternion.CreateFromAxisAngle(Vector3.UnitX, _tilt) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, turnOverPlanet);
    }

    private readonly Vector3 GetAim(in Sky sky)
    {
        var share = Maths.Log(_distance / StartsAimingAtSunDistance) / Maths.Log(AimsAtSunDistance / StartsAimingAtSunDistance);
        var clamped = Math.Clamp(share, 0, 1);
        var shareOfAimAtSun = clamped * clamped * (3 - (2 * clamped));
        return sky.SunPosition * shareOfAimAtSun;
    }

    private void Turn(Vector2 movement, float imageHeight)
    {
        var distanceToSurface = Math.Min(_distance, LetsGoDistance) - 1;
        var visibleHeight = 2 * distanceToSurface * Maths.Tan(FieldOfView / 2);
        var radiansPerPixel = visibleHeight / imageHeight;
        _turn = MathF.IEEERemainder(_turn + (movement.X * radiansPerPixel), MathF.Tau);
        _tilt = Math.Clamp(_tilt + (movement.Y * radiansPerPixel), -MathF.PI / 2, MathF.PI / 2);
    }

    private void Zoom(float notches, float spin)
    {
        var turnedWithPlanet = TurnsWithPlanet;
        var distanceToSurface = (_distance - 1) * Maths.Pow(ZoomPerNotch, notches);
        _distance = Math.Clamp(1 + distanceToSurface, ClosestDistance, FarthestDistance);
        if (turnedWithPlanet == TurnsWithPlanet)
        {
            return;
        }

        _turn = MathF.IEEERemainder(turnedWithPlanet ? _turn + spin : _turn - spin, MathF.Tau);
    }
}
