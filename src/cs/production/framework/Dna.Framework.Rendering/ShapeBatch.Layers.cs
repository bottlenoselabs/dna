// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int IsAddedLayer = 1;

    public void BeginLayer(float opacity)
    {
        BeginLayer(opacity, default);
    }

    public void BeginLayer(float opacity, in ShapeLayerOptions options)
    {
        if (_leftOutLayerCount > 0 || !CanDrawLayer(options) || !(opacity > 0))
        {
            _leftOutLayerCount++;
            return;
        }

        var deviation = options.BlurPixels > 0 ? Math.Min(options.BlurPixels, MaximumLayerBlurPixels) : 0;
        var isDrawnDirectly = opacity >= 1 && options.Clip.Index == 0 && deviation == 0 && !options.IsAdded;
        if (_layers.Count == _layers.Capacity || (!isDrawnDirectly && IsFull))
        {
            LogFull();
            _leftOutLayerCount++;
            return;
        }

        var layer = new ShapeLayer
        {
            Start = _shapes.Count,
            OuterIndex = _openLayer,
            Level = _layers[_openLayer].Level + (isDrawnDirectly ? 0 : 1),
            IsDrawnDirectly = isDrawnDirectly,
            Deviation = deviation,
            PixelsPerTexel = GetPixelsPerTexel(deviation)
        };
        _openLayer = _layers.Count;
        _ = _layers.Add(layer);
        if (isDrawnDirectly)
        {
            return;
        }

        var picture = new Shape
        {
            Kind = ShapeKind.Layer,
            PlaneIndex = _openLayer,
            KindValues = new Vector4(0, 0, Math.Min(opacity, 1), 0),
            Variant = (options.Clip.Index << ClipIndexShift) | (options.IsAdded ? IsAddedLayer : 0)
        };
        _ = _shapes.Add(picture);
    }

    public void EndLayer()
    {
        if (_leftOutLayerCount > 0)
        {
            _leftOutLayerCount--;
            return;
        }

        if (_openLayer == 0 || _layers[_openLayer].IsClip)
        {
            Checks.Fail("ShapeBatch.EndLayer was called without a BeginLayer before it."u8);
            return;
        }

        CloseLayer();
    }

    private static ShapeArguments CreateLayerValues(in ShapeArguments image, in ShapeLayer layer)
    {
        var size = layer.Bounds.Maximum - layer.Bounds.Minimum;
        var scale = size / image.ImageSize;
        var middle = (layer.Bounds.Minimum + layer.Bounds.Maximum) / image.ImageSize;
        var layerToImage = new Vector4(
            scale.X,
            scale.Y,
            middle.X - 1,
            1 - middle.Y);
        return image with
        {
            LayerToImage = layerToImage,
            ImageSize = size,
            WorldToClipRow1 = ToLayer(image.WorldToClipRow1, layerToImage),
            WorldToClipRow2 = ToLayer(image.WorldToClipRow2, layerToImage),
            WorldToClipRow3 = ToLayer(image.WorldToClipRow3, layerToImage),
            WorldToClipRow4 = ToLayer(image.WorldToClipRow4, layerToImage)
        };
    }

    private static Vector4 ToLayer(in Vector4 clip, in Vector4 layerToImage)
    {
        return new Vector4(
            (clip.X - (layerToImage.Z * clip.W)) / layerToImage.X,
            (clip.Y - (layerToImage.W * clip.W)) / layerToImage.Y,
            clip.Z,
            clip.W);
    }

    private readonly bool CanDrawLayer(in ShapeLayerOptions options)
    {
        if (_usesDepth)
        {
            Checks.Fail("A ShapeBatch with a DepthCompare can't have layers."u8);
            return false;
        }

        return IsOutsideADrawnClip() && HasClip(options.Clip);
    }

    private void CloseLayer()
    {
        ref var layer = ref _layers[_openLayer];
        layer.End = _shapes.Count;
        _openLayer = layer.OuterIndex;
        _leftOutLayerCount = layer.OuterLeftOutCount;
    }

    private void CloseLayers()
    {
        if (_openLayer == 0 && _leftOutLayerCount == 0)
        {
            return;
        }

        Checks.Fail("A ShapeBatch has a layer or a clip that isn't ended: call EndLayer for each BeginLayer, and EndClip for each BeginClip."u8);
        while (_openLayer != 0)
        {
            CloseLayer();
        }
    }

    private ArrayFrozen<ShapeLayerOrder> PlaceLayers(
        in Matrix4x4 worldToClip,
        Vector2 imageSize,
        MemoryAllocatorLinearCpu memoryCpu)
    {
        SetMargins();
        SetBounds(worldToClip, imageSize, areClips: true);
        SetBounds(worldToClip, imageSize, areClips: false);
        var count = 0;
        var largest = Vector2.Zero;
        var smallestPixelsPerTexel = float.MaxValue;
        foreach (ref readonly var layer in _layers.AsSpan())
        {
            if (!layer.IsOnImage)
            {
                continue;
            }

            count++;
            var size = layer.Bounds.Maximum - layer.Bounds.Minimum;
            largest = ShapeLayerTextures.CanHave(size) ? Vector2.Max(largest, size) : largest;
            smallestPixelsPerTexel = layer.IsBlurred ? Math.Min(smallestPixelsPerTexel, layer.PixelsPerTexel) : smallestPixelsPerTexel;
        }

        if (count == 0)
        {
            return default;
        }

        var order = SortLayers(count, memoryCpu);
        var room = GetRoom(RoundUpToEven(imageSize), largest);
        var hasBlur = smallestPixelsPerTexel < float.MaxValue;
        var blurredScale = smallestPixelsPerTexel > 1 ? 0.5f : 1;
        var madeToBlur = hasBlur ? _layerTextures.MakeRoomToBlur(room * blurredScale, _colorFormat) : Result.Success;
        var made = Result.Success;
        var level = 0;
        var shelves = default(ShapeLayerShelves);
        foreach (ref readonly var next in order.AsSpan())
        {
            if (next.Level != level)
            {
                level = next.Level;
                shelves = default;
                made = _layerTextures.MakeRoom(level, room, _colorFormat);
            }

            ref var layer = ref _layers[next.Index];
            var madeForLayer = layer.IsBlurred && madeToBlur.IsError ? madeToBlur : made;
            if (madeForLayer.IsError)
            {
                LeaveOut(ref layer, madeForLayer.Error);
                continue;
            }

            PlaceLayer(
                ref layer,
                ref shelves,
                room,
                blurredScale);
        }

        return order;
    }

    private readonly ArrayFrozen<ShapeLayerOrder> SortLayers(int count, MemoryAllocatorLinearCpu memoryCpu)
    {
        var order = memoryCpu.CreateArrayFrozen<ShapeLayerOrder>(count);
        var next = 0;
        for (var index = 1; index < _layers.Count; index++)
        {
            ref readonly var layer = ref _layers[index];
            if (!layer.IsOnImage)
            {
                continue;
            }

            order[next] = new ShapeLayerOrder
            {
                Index = index,
                Level = layer.Level,
                Height = layer.Bounds.Maximum.Y - layer.Bounds.Minimum.Y
            };
            next++;
        }

        order.AsSpan().Sort();
        return order;
    }

    private void PlaceLayer(
        ref ShapeLayer layer,
        ref ShapeLayerShelves shelves,
        Vector2 room,
        float blurredScale)
    {
        var size = layer.Bounds.Maximum - layer.Bounds.Minimum;
        var textureSize = room * new Vector2(1, ShapeLayerTextures.ImagesPerTexture);
        if (!shelves.TryPlace(size, textureSize, out layer.PositionInTexture))
        {
            LeaveOut(ref layer, Error.Create(ErrorCode.OutOfRange, "layers at the same level can cover {0} images at most, and so can clips."u8, ShapeLayerTextures.ImagesPerTexture));
            return;
        }

        layer.PositionInBlurred = layer.PositionInTexture * blurredScale;
        var texture = layer.IsBlurred ? _layerTextures.Blurred : _layerTextures.Get(layer.Level);
        var position = layer.IsBlurred ? layer.PositionInBlurred : layer.PositionInTexture;
        ref var picture = ref _shapes[layer.Start];
        picture.Center = (layer.Bounds.Minimum + layer.Bounds.Maximum) / 2;
        picture.HalfSize = size / 2;
        picture.KindValues = new Vector4(
            position.X,
            position.Y,
            picture.KindValues.Z,
            layer.IsBlurred ? layer.PixelsPerTexel : 0);
        picture.CornerRadii = new Vector4(
            texture.Width,
            texture.Height,
            0,
            0);
        picture.Image = texture.GpuId;
    }

    private readonly int GetNext(int shapeIndex)
    {
        ref readonly var shape = ref _shapes[shapeIndex];
        return shape.Kind == ShapeKind.Layer ? _layers[shape.PlaneIndex].End : shapeIndex + 1;
    }

    private readonly ArrayFrozen<ShapeLayerDraw> CreateLayerDraws(
        in ShapeArguments values,
        ArrayFrozen<ShapeLayerOrder> order,
        MemoryAllocatorLinearCpu memoryCpu,
        MemoryAllocatorLinearGpu memoryGpu)
    {
        if (!order.IsAlive)
        {
            return default;
        }

        var count = 0;
        foreach (ref readonly var placed in order.AsSpan())
        {
            ref readonly var layer = ref _layers[placed.Index];
            count += layer.IsOnImage ? 1 + CountBlurSteps(layer) : 0;
        }

        if (count == 0)
        {
            return default;
        }

        var draws = memoryCpu.CreateArrayFrozen<ShapeLayerDraw>(count);
        var next = draws.AsSpan();
        var remaining = order.AsSpan();
        var passIndex = 0;
        while (!remaining.IsEmpty)
        {
            var level = remaining[..CountSameLevel(remaining)];
            remaining = remaining[level.Length..];
            passIndex++;
            foreach (ref readonly var placed in level)
            {
                ref readonly var layer = ref _layers[placed.Index];
                if (!layer.IsOnImage)
                {
                    continue;
                }

                next[0] = CreateLayerDraw(
                    values,
                    layer,
                    passIndex,
                    memoryCpu,
                    memoryGpu);
                next = next[1..];
            }

            for (var step = ShapeBlurStep.Shrink; step <= ShapeBlurStep.Up; step++)
            {
                passIndex++;
                foreach (ref readonly var placed in level)
                {
                    ref readonly var layer = ref _layers[placed.Index];
                    if (!layer.IsOnImage || !HasBlurStep(layer, step))
                    {
                        continue;
                    }

                    next[0] = CreateBlurDraw(
                        layer,
                        step,
                        passIndex,
                        memoryCpu,
                        memoryGpu);
                    next = next[1..];
                }
            }
        }

        return draws;
    }

    private readonly ShapeLayerDraw CreateLayerDraw(
        in ShapeArguments values,
        in ShapeLayer layer,
        int passIndex,
        MemoryAllocatorLinearCpu memoryCpu,
        MemoryAllocatorLinearGpu memoryGpu)
    {
        var layerPipelines = _pipelines.AsSpan()[..^BlurPipelineCount][^PipelineCountWithClipped..];
        var layerValues = CreateLayerValues(values, layer);
        var viewport = new GpuViewport
        {
            Position = layer.PositionInTexture,
            Size = layerValues.ImageSize
        };
        return new ShapeLayerDraw
        {
            Target = _layerTextures.Get(layer.Level),
            PassIndex = passIndex,
            Viewport = viewport,
            Draws = CreateDraws(
                layerPipelines,
                ref layerValues,
                layer.Start + 1,
                layer.End,
                memoryCpu,
                memoryGpu)
        };
    }

    private void LeaveOut(ref ShapeLayer layer, in Error reason)
    {
        layer.Bounds = default;
        layer.IsLeftOut = true;
        if (_isLayerLeftOutLogged)
        {
            return;
        }

        _isLayerLeftOutLogged = true;
        Log.Warning("A ShapeBatch leaves out layers or clips, draw fewer or smaller ones at once: {0}"u8, reason);
    }
}
