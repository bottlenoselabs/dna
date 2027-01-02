// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int ClipIndexShift = 18;
    private const int LargestMaximumClipCount = (1 << (32 - ClipIndexShift)) - 1;

    public ShapeClip AddClip(
        ShapePlane plane,
        Vector2 center,
        Vector2 size,
        in ShapeClipOptions options)
    {
        if (!HasPlane(plane) || !HasClip(options.Inside))
        {
            return new ShapeClip(-1);
        }

        if (_clips.Count == _clips.Capacity)
        {
            LogFull();
            return new ShapeClip(-1);
        }

        var halfSize = Vector2.Max(size / 2, Vector2.Zero);
        var largestRadius = Math.Min(halfSize.X, halfSize.Y);
        var right = Rotate(Vector2.UnitX, options.Rotation);
        ref readonly var axes = ref _planes[plane.Index];
        var area = new ShapeClipArea
        {
            Axes = new ShapePlaneAxes
            {
                Right = (axes.Right * right.X) + (axes.Up * right.Y),
                Up = (axes.Up * right.X) - (axes.Right * right.Y),
                Origin = axes.Origin + (axes.Right * center.X) + (axes.Up * center.Y)
            },
            CornerRadii = Vector4.Clamp(options.CornerRadii.FromBottomLeft, Vector4.Zero, new Vector4(largestRadius)),
            HalfSize = halfSize,
            OuterIndex = options.Inside.Index,
            EdgePixels = options.EdgePixels,
            IsInverted = options.IsInverted,
            NeedsDrawnClip = _clips[options.Inside.Index].NeedsDrawnClip
        };
        _ = _clips.Add(area);
        return new ShapeClip(_clips.Count - 1);
    }

    private readonly ShapeClipValues GetClipValues(in ShapeClipArea area, in Matrix4x4 worldToClip)
    {
        if (area.LayerIndex > 0)
        {
            return GetDrawnClipValues(area);
        }

        var right = TransformToImage(area.Axes.Right, worldToClip);
        var up = TransformToImage(area.Axes.Up, worldToClip);
        var origin = TransformToImage(area.Axes.Origin, worldToClip);
        var toRight = Vector3.Cross(up, origin);
        var volume = Vector3.Dot(right, toRight);
        var scale = volume == 0 ? 0 : 1 / volume;
        return new ShapeClipValues
        {
            ToRight = new Vector4(toRight * scale, 0),
            ToUp = new Vector4(Vector3.Cross(origin, right) * scale, 0),
            ToDepth = new Vector4(Vector3.Cross(right, up) * scale, 0),
            CornerRadii = area.CornerRadii,
            HalfSize = area.HalfSize,
            OuterIndex = area.OuterIndex,
            EdgePixels = area.EdgePixels,
            IsInverted = area.IsInverted ? 1 : 0
        };
    }

    private static Vector3 TransformToImage(in Vector4 world, in Matrix4x4 worldToClip)
    {
        var position = Vector4.Transform(world, worldToClip);
        return new Vector3(position.X, position.Y, position.W);
    }

    private readonly bool HasClip(ShapeClip clip)
    {
        if (clip.Index < _clips.Count)
        {
            return clip.Index >= 0;
        }

        Checks.Fail("A ShapeClip isn't in this ShapeBatch now: add the clips again after each ShapeBatch.CreateFrameDrawer."u8);
        return false;
    }
}
