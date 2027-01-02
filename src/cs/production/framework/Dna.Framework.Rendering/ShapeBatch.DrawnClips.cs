// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    public void BeginClip()
    {
        BeginClip(default);
    }

    public void BeginClip(in ShapeClipDrawnOptions options)
    {
        if (!CanDrawClip(options))
        {
            _leftOutLayerCount++;
            return;
        }

        if (_layers.Count == _layers.Capacity || _clips.Count == _clips.Capacity || IsFull)
        {
            LogFull();
            _leftOutLayerCount++;
            return;
        }

        var area = new ShapeClipArea
        {
            OuterIndex = options.Inside.Index,
            LayerIndex = _layers.Count,
            IsInverted = options.IsInverted,
            NeedsDrawnClip = true
        };
        var layer = new ShapeLayer
        {
            Start = _shapes.Count,
            OuterIndex = _openLayer,
            Level = ShapeLayer.ClipLevel,
            OuterLeftOutCount = _leftOutLayerCount,
            ClipIndex = _clips.Count
        };
        _leftOutLayerCount = 0;
        _openLayer = _layers.Count;
        var marker = new Shape
        {
            Kind = ShapeKind.Layer,
            PlaneIndex = _openLayer
        };
        _ = _shapes.Add(marker);
        _ = _layers.Add(layer);
        _ = _clips.Add(area);
    }

    public ShapeClip EndClip()
    {
        if (_leftOutLayerCount > 0)
        {
            _leftOutLayerCount--;
            return new ShapeClip(-1);
        }

        if (!_layers[_openLayer].IsClip)
        {
            Checks.Fail("ShapeBatch.EndClip was called without a BeginClip before it."u8);
            return new ShapeClip(-1);
        }

        var clip = new ShapeClip(_layers[_openLayer].ClipIndex);
        CloseLayer();
        return clip;
    }

    private void LeaveOutOpenClip()
    {
        ref var layer = ref _layers[_openLayer];
        layer.IsLeftOut = layer.IsClip;
    }

    private readonly bool CanDrawClip(in ShapeClipDrawnOptions options)
    {
        if (_usesDepth)
        {
            Checks.Fail("A ShapeBatch with a DepthCompare can't have clips that are drawn."u8);
            return false;
        }

        return IsOutsideADrawnClip() && HasClip(options.Inside);
    }

    private readonly bool IsOutsideADrawnClip()
    {
        if (!_layers[_openLayer].IsClip)
        {
            return true;
        }

        Checks.Fail("A layer or a clip began between ShapeBatch.BeginClip and EndClip: only shapes can be there."u8);
        return false;
    }

    private readonly bool CanClip(ShapeClip clip)
    {
        if (!HasClip(clip))
        {
            return false;
        }

        if (!_layers[_openLayer].IsClip || !_clips[clip.Index].NeedsDrawnClip)
        {
            return true;
        }

        Checks.Fail("A shape between ShapeBatch.BeginClip and EndClip has a Clip that needs a drawn one: only clips from AddClip that aren't inside a drawn one can be there."u8);
        return false;
    }

    private readonly ShapeClipValues GetDrawnClipValues(in ShapeClipArea area)
    {
        ref readonly var layer = ref _layers[area.LayerIndex];
        return new ShapeClipValues
        {
            OuterIndex = area.OuterIndex,
            DrawnMinimum = layer.Bounds.Minimum,
            DrawnMaximum = layer.Bounds.Maximum,
            PositionInTexture = layer.PositionInTexture,
            IsDrawn = 1,
            IsInverted = area.IsInverted && !layer.IsLeftOut ? 1 : 0
        };
    }

    private readonly int SkipDrawnClips(int shapeIndex, int last)
    {
        while (shapeIndex < last && _shapes[shapeIndex].Kind == ShapeKind.Layer && _layers[_shapes[shapeIndex].PlaneIndex].IsClip)
        {
            shapeIndex = _layers[_shapes[shapeIndex].PlaneIndex].End;
        }

        return shapeIndex;
    }
}
