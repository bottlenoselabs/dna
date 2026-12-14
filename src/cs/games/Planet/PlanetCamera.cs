// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetCamera
{
    private const float FieldOfView = MathF.PI / 4;
    private const float NearDistance = 0.05f;
    private const float FarDistance = 20;
    private const float ClosestDistance = 1.5f;
    private const float FarthestDistance = 6;
    private const float ZoomPerNotch = 0.9f;

    private static readonly Vector3 LightFromCamera = Vector3.Normalize(new Vector3(-0.5f, 0.6f, 0.8f));

    private float _turn;
    private float _tilt;
    private float _distance;
    private bool _isDragging;

    public PlanetCamera()
    {
        _tilt = 0.4f;
        _distance = 3;
    }

    public readonly Vector3 LightDirection => Vector3.Transform(LightFromCamera, Quaternion.Inverse(Rotation));

    private readonly Quaternion Rotation => Quaternion.CreateFromAxisAngle(Vector3.UnitX, _tilt) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, _turn);

    public void Handle(in InputEvent inputEvent, int screenHeight)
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
                Turn(inputEvent.MouseMovement, screenHeight);
                break;
            case InputEventType.MouseWheel:
                Zoom(inputEvent.MouseWheel.Y);
                break;
        }
    }

    public readonly Matrix4x4 GetWorldToScreen(int width, int height)
    {
        var worldToCamera = Matrix4x4.CreateFromQuaternion(Rotation) * Matrix4x4.CreateTranslation(0, 0, -_distance);
        var cameraToScreen = Matrix4x4.CreatePerspectiveFieldOfView(FieldOfView, (float)width / height, NearDistance, FarDistance);
        var nearIsOne = Matrix4x4.Identity;
        nearIsOne.M33 = -1;
        nearIsOne.M43 = 1;
        return worldToCamera * cameraToScreen * nearIsOne;
    }

    private void Turn(Vector2 movement, int screenHeight)
    {
        var distanceToSurface = _distance - 1;
        var visibleHeight = 2 * distanceToSurface * MathF.Tan(FieldOfView / 2);
        var radiansPerPixel = visibleHeight / screenHeight;
        _turn = MathF.IEEERemainder(_turn + (movement.X * radiansPerPixel), MathF.Tau);
        _tilt = Math.Clamp(_tilt + (movement.Y * radiansPerPixel), -MathF.PI / 2, MathF.PI / 2);
    }

    private void Zoom(float notches)
    {
        var distanceToSurface = (_distance - 1) * MathF.Pow(ZoomPerNotch, notches);
        _distance = Math.Clamp(1 + distanceToSurface, ClosestDistance, FarthestDistance);
    }
}
