// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int HasGradient = 1 << 16;
    private const int HasBorderGradient = 1 << 17;
    private const float SmallestSquaredLength = 1e-20f;

    public ShapeGradient AddGradient(in ShapeGradientOptions options)
    {
        return AddGradient(default, options);
    }

    public ShapeGradient AddGradient(ReadOnlySpan<ShapeGradientStop> stops, in ShapeGradientOptions options)
    {
        if (!AreInOrder(stops))
        {
            Checks.Fail("ShapeBatch.AddGradient takes stops in order, with positions from 0 to 1."u8);
            return default;
        }

        var startToEnd = options.End - options.Start;
        var isPoint = !(startToEnd.LengthSquared() > SmallestSquaredLength);
        var isPastEnd = isPoint && options.Kind != ShapeGradientKind.Conical;
        var drawnStops = isPastEnd ? default : stops;
        if (_gradients.Count == _gradients.Capacity || drawnStops.Length > _gradientStops.Capacity - _gradientStops.Count)
        {
            LogFull();
            return default;
        }

        var repeat = GetRepeat(options);
        var endColor = GetOklab(options.EndColor);
        var gradient = new ShapeGradientValues
        {
            StartColor = isPastEnd ? endColor : GetOklab(options.StartColor),
            EndColor = endColor,
            Start = options.Start,
            TowardEnd = isPoint ? Vector2.UnitX : startToEnd / startToEnd.LengthSquared(),
            Kind = options.Kind,
            Repeat = repeat,
            IsOnShape = options.IsOnShape ? 1 : 0,
            FirstStop = _gradientStops.Count,
            StopCount = drawnStops.Length
        };
        _ = _gradients.Add(gradient);
        foreach (ref readonly var stop in drawnStops)
        {
            var values = new ShapeGradientStopValues
            {
                Color = GetOklab(stop.Color),
                Position = GetPosition(stop.Position, repeat),
                ColorShare = stop.Position
            };
            _ = _gradientStops.Add(values);
        }

        return new ShapeGradient(_gradients.Count - 1);
    }

    private static bool AreInOrder(ReadOnlySpan<ShapeGradientStop> stops)
    {
        var last = 0f;
        foreach (ref readonly var stop in stops)
        {
            if (!(stop.Position >= last && stop.Position <= 1))
            {
                return false;
            }

            last = stop.Position;
        }

        return true;
    }

    private static ShapeGradientRepeat GetRepeat(in ShapeGradientOptions options)
    {
        var isSpiral = options.Kind is ShapeGradientKind.SpiralClockwise or ShapeGradientKind.SpiralCounterclockwise;
        var alwaysRestarts = options.Kind == ShapeGradientKind.Conical || (isSpiral && options.Repeat == ShapeGradientRepeat.None);
        return alwaysRestarts ? ShapeGradientRepeat.Restart : options.Repeat;
    }

    private static float GetPosition(float colorShare, ShapeGradientRepeat repeat)
    {
        return repeat == ShapeGradientRepeat.MirrorSmooth ? Maths.Acos(1 - (2 * colorShare)) / MathF.PI : colorShare;
    }

    private static Vector4 GetOklab(Color color)
    {
        var linear = color.ToLinear();
        var longWaves = GetCubeRoot((0.4122214708f * linear.X) + (0.5363325363f * linear.Y) + (0.0514459929f * linear.Z));
        var mediumWaves = GetCubeRoot((0.2119034982f * linear.X) + (0.6806995451f * linear.Y) + (0.1073969566f * linear.Z));
        var shortWaves = GetCubeRoot((0.0883024619f * linear.X) + (0.2817188376f * linear.Y) + (0.6299787005f * linear.Z));
        var lightness = (0.2104542553f * longWaves) + (0.7936177850f * mediumWaves) - (0.0040720468f * shortWaves);
        var greenToRed = (1.9779984951f * longWaves) - (2.4285922050f * mediumWaves) + (0.4505937099f * shortWaves);
        var blueToYellow = (0.0259040371f * longWaves) + (0.7827717662f * mediumWaves) - (0.8086757660f * shortWaves);
        return new Vector4(new Vector3(lightness, greenToRed, blueToYellow) * linear.W, linear.W);
    }

    private static float GetCubeRoot(float value)
    {
        return value > 0 ? Maths.Pow(value, 1 / 3f) : 0;
    }

    private static Color GetIndexAsColor(int index)
    {
        return new Color(
            (byte)index,
            (byte)(index >> 8),
            (byte)(index >> 16),
            (byte)(index >> 24));
    }

    private static void SetGradients(ref Shape shape, in ShapeOptions options)
    {
        if (options.Gradient.Index > 0)
        {
            shape.Color = GetIndexAsColor(options.Gradient.Index);
            shape.Variant |= HasGradient;
        }

        if (options.BorderGradient.Index > 0)
        {
            shape.BorderColor = GetIndexAsColor(options.BorderGradient.Index);
            shape.Variant |= HasBorderGradient;
        }
    }
}
