// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const float SmallestDepth = 1e-5f;
    private const int SliceMask = 0xFF;
    private const float RingFade = 2;
    private const float SmallestDepthShare = 0.01f;
    private const float SmallestSlant = 0.01f;
    private const float SmallestArea = 1e-20f;
    private const float SmallestMiterReach = 1.41421356f;
    private const float LargestDepthShareAcrossClip = 0.01f;

    private static ShapeBounds GetBoundsOnImage(
        in Shape shape,
        in ShapePlaneAxes axes,
        in Matrix4x4 worldToClip,
        Vector2 imageSize)
    {
        GetReach(
            shape,
            out var minimum,
            out var maximum,
            out var reachPixels);
        var (x, y) = (shape.Right.X, shape.Right.Y);
        var right = TransformToImage((axes.Right * x) + (axes.Up * y), worldToClip);
        var up = TransformToImage((axes.Up * x) - (axes.Right * y), worldToClip);
        var center = TransformToImage(axes.Origin + (axes.Right * shape.Center.X) + (axes.Up * shape.Center.Y), worldToClip);
        var bounds = ShapeBounds.Nothing;
        var behindCount = 0;
        for (var corner = 0; corner < 4; corner++)
        {
            var side = new Vector2((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1);
            var fromCenter = new Vector2(side.X < 0 ? minimum.X : maximum.X, side.Y < 0 ? minimum.Y : maximum.Y);
            var onImage = center + (right * fromCenter.X) + (up * fromCenter.Y);
            if (!(onImage.Z > SmallestDepth))
            {
                behindCount++;
                continue;
            }

            var outset = GetOutset(
                side * reachPixels,
                onImage,
                right,
                up,
                imageSize);
            var pastEdge = onImage + (right * outset.X) + (up * outset.Y);
            if (!(pastEdge.Z > SmallestDepth))
            {
                return ShapeBounds.Everything;
            }

            bounds = bounds
                .With(ToPixel(onImage, imageSize), reachPixels)
                .With(ToPixel(pastEdge, imageSize), 0);
        }

        return behindCount is 0 or 4 ? bounds : ShapeBounds.Everything;
    }

    private static Vector2 GetOutset(
        Vector2 pixels,
        Vector3 onImage,
        Vector3 right,
        Vector3 up,
        Vector2 imageSize)
    {
        var alongRight = GetPixelsPerUnit(onImage, right, imageSize);
        var alongUp = GetPixelsPerUnit(onImage, up, imageSize);
        var lengths = new Vector2(alongRight.Length(), alongUp.Length());
        var area = Math.Abs((alongRight.X * alongUp.Y) - (alongRight.Y * alongUp.X));
        var smallestArea = Math.Max(lengths.X * lengths.Y * SmallestSlant, SmallestArea);
        var outset = pixels * new Vector2(lengths.Y, lengths.X) / Math.Max(area, smallestArea);
        var deeper = (right.Z * outset.X) + (up.Z * outset.Y);
        return outset / Math.Clamp(1 - (deeper / onImage.Z), SmallestDepthShare, 1);
    }

    private static Vector2 GetPixelsPerUnit(
        Vector3 onImage,
        Vector3 axis,
        Vector2 imageSize)
    {
        var movement = (new Vector2(axis.X, axis.Y) * onImage.Z) - (new Vector2(onImage.X, onImage.Y) * axis.Z);
        return movement / (onImage.Z * onImage.Z) * imageSize / 2;
    }

    private static Vector2 ToPixel(Vector3 onImage, Vector2 imageSize)
    {
        var share = (new Vector2(onImage.X, -onImage.Y) / onImage.Z) + Vector2.One;
        return share * imageSize / 2;
    }

    private static Vector2 RoundDownToEven(Vector2 value)
    {
        return new Vector2(MathF.Floor(value.X / 2), MathF.Floor(value.Y / 2)) * 2;
    }

    private static Vector2 RoundUpToEven(Vector2 value)
    {
        return -RoundDownToEven(-value);
    }

    private static ShapeBounds Clamp(
        in ShapeBounds bounds,
        Vector2 imageSize,
        float marginPixels)
    {
        var margin = new Vector2(marginPixels);
        var farthest = RoundUpToEven(imageSize) + margin;
        return new ShapeBounds
        {
            Minimum = Vector2.Clamp(RoundDownToEven(bounds.Minimum), -margin, farthest),
            Maximum = Vector2.Clamp(RoundUpToEven(bounds.Maximum), -margin, farthest)
        };
    }

    private static void GetReach(
        in Shape shape,
        out Vector2 minimum,
        out Vector2 maximum,
        out float reachPixels)
    {
        var edgePixels = shape.EdgePixels > 0 ? shape.EdgePixels : 1;
        if (shape.Kind is not (ShapeKind.PathSegment or ShapeKind.PathSegmentTapered or ShapeKind.PathSegmentDashed))
        {
            var isRing = (shape.Variant & SliceMask) != 0;
            var blur = (shape.Variant & IsBlurred) != 0 ? shape.Deviation * ShapeBounds.DeviationsInBlur : 0;
            maximum = shape.HalfSize + new Vector2(blur);
            minimum = -maximum;
            reachPixels = shape.OutsetPixels + (edgePixels * (isRing ? RingFade : 1));
            return;
        }

        var start = new Vector2(shape.KindValues.X, shape.KindValues.Y);
        var end = new Vector2(shape.KindValues.Z, shape.KindValues.W);
        var startJoin = (ShapeJoin)(shape.Variant & JoinMask);
        var endJoin = (ShapeJoin)((shape.Variant >> EndJoinShift) & JoinMask);
        var hasMiter = startJoin == ShapeJoin.Miter || endJoin == ShapeJoin.Miter;
        var miterReach = hasMiter ? Math.Max(shape.Hue, SmallestMiterReach) : SmallestMiterReach;
        var halfWidth = Math.Max(shape.ClipMinimum.Y, shape.ClipMaximum.X);
        var isWidthOnPlane = (shape.Variant & IsWidthOnPlane) != 0;
        var reach = new Vector2(isWidthOnPlane ? halfWidth * miterReach : 0);
        minimum = Vector2.Min(start, end) - reach;
        maximum = Vector2.Max(start, end) + reach;
        reachPixels = ((isWidthOnPlane ? 0 : halfWidth) + edgePixels) * miterReach;
    }

    private static bool IsTilted(in ShapeClipArea area, in Matrix4x4 worldToClip)
    {
        var right = TransformToImage(area.Axes.Right, worldToClip);
        var up = TransformToImage(area.Axes.Up, worldToClip);
        var center = TransformToImage(area.Axes.Origin, worldToClip);
        var depthAcross = (Math.Abs(right.Z) * area.HalfSize.X) + (Math.Abs(up.Z) * area.HalfSize.Y);
        return !(depthAcross <= center.Z * LargestDepthShareAcrossClip);
    }

    private void SetBounds(
        in Matrix4x4 worldToClip,
        Vector2 imageSize,
        bool areClips)
    {
        for (var index = _layers.Count - 1; index > 0; index--)
        {
            ref var layer = ref _layers[index];
            if (layer.IsClip != areClips)
            {
                continue;
            }

            layer.Bounds = layer.IsDrawnDirectly || layer.IsLeftOut ? default : GetBoundsOnImage(layer, worldToClip, imageSize);
        }
    }

    private readonly ShapeBounds GetClipBounds(
        int clipIndex,
        in Matrix4x4 worldToClip,
        Vector2 imageSize)
    {
        var bounds = ShapeBounds.Everything;
        for (var index = clipIndex; index != 0; index = _clips[index].OuterIndex)
        {
            ref readonly var area = ref _clips[index];
            if (area.IsInverted || (area.LayerIndex == 0 && IsTilted(area, worldToClip)))
            {
                continue;
            }

            if (area.LayerIndex > 0)
            {
                bounds = bounds.Intersect(_layers[area.LayerIndex].Bounds);
                continue;
            }

            var rectangle = new Shape
            {
                HalfSize = area.HalfSize,
                Right = Vector2.UnitX,
                EdgePixels = area.EdgePixels
            };
            var onImage = GetBoundsOnImage(
                rectangle,
                area.Axes,
                worldToClip,
                imageSize);
            bounds = bounds.Intersect(onImage);
        }

        return bounds;
    }

    private readonly ShapeBounds GetBoundsOnImage(
        in ShapeLayer layer,
        in Matrix4x4 worldToClip,
        Vector2 imageSize)
    {
        var bounds = ShapeBounds.Nothing;
        for (var index = layer.Start + 1; index < layer.End; index = GetNext(index))
        {
            ref readonly var shape = ref _shapes[index];
            if (shape.Kind != ShapeKind.Layer)
            {
                var added = GetBoundsOnImage(
                    shape,
                    _planes[shape.PlaneIndex],
                    worldToClip,
                    imageSize);
                bounds = bounds.With(added);
            }
            else if (_layers[shape.PlaneIndex].IsOnImage && !_layers[shape.PlaneIndex].IsClip)
            {
                bounds = bounds.With(_layers[shape.PlaneIndex].Bounds);
            }
        }

        var reach = GetBlurReach(layer);
        var shrinkMargin = GetShrinkMargin(layer);
        var clip = GetClipBounds(_shapes[layer.Start].Variant >>> ClipIndexShift, worldToClip, imageSize);
        var drawn = Clamp(bounds.Intersect(clip.Grow(reach)), imageSize, layer.MarginPixels);
        var blurred = Clamp(bounds.Grow(reach).Intersect(clip.Grow(shrinkMargin)), imageSize, layer.MarginPixels - reach + shrinkMargin);
        return drawn.IsEmpty || blurred.IsEmpty ? default : drawn.With(blurred);
    }
}
