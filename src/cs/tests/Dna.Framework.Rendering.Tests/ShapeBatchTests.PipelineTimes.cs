// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private static readonly string[] KindNames = ["plain", "gradient", "path", "tapered path", "dashed path", "dashed", "blurred", "layer"];

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void WhenEachPipelineIsDrawnWithAgain_ThenItsTimesAreWritten(bool isMultisampled, bool usesDepth)
    {
        var file = Environment.GetEnvironmentVariable("DNA_PIPELINE_TIMES");
        Assert.SkipWhen(file == null, "Only for timing.");
        var options = new ShapeBatchOptions
        {
            IsMultisampled = isMultisampled,
            DepthCompare = usesDepth ? GpuCompare.Greater : GpuCompare.None
        };
        InitializeOrSkip(options);
        var shared = _shapes;
        _ = DrawAndRead();
        _ = DrawAndRead();
        var lines = new List<string> { FormattableString.Invariant($"## multisampled {isMultisampled}, depth {usesDepth}; an empty frame is {Time(static () => { }):0.0} ms") };
        for (var batch = 1; batch <= 2; batch++)
        {
            var start = Stopwatch.GetTimestamp();
            _shapes = SharedShapeBatch.Create(options with { ColorFormat = GpuPixelFormat.Rgba8Unorm });
            lines.Add(FormattableString.Invariant($"batch {batch}: made in {Stopwatch.GetElapsedTime(start).TotalMilliseconds:0} ms"));
            for (var index = 0; index < 2 * KindNames.Length; index++)
            {
                var kind = index % KindNames.Length;
                if (kind == KindNames.Length - 1 && usesDepth)
                {
                    continue;
                }

                var isClipped = index >= KindNames.Length;
                var times = new double[3];
                for (var draw = 0; draw < times.Length; draw++)
                {
                    times[draw] = Time(() => AddKind(kind, isClipped));
                }

                lines.Add(string.Create(CultureInfo.InvariantCulture, $"  {(isClipped ? "clipped " : string.Empty) + KindNames[kind],-22} first {times[0],8:0.0} ms, second {times[1],6:0.0}, third {times[2],6:0.0}"));
            }

            _shapes.Destroy();
        }

        _shapes = shared;
        System.IO.File.AppendAllLines(file!, lines);
    }

    private double Time(Action add)
    {
        _shapes.Clear();
        add();
        var start = Stopwatch.GetTimestamp();
        _ = DrawAndRead();
        return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    private void AddKind(int kind, bool isClipped)
    {
        var clip = isClipped ? _shapes.AddClip(default, Middle, new Vector2(32), default) : default;
        var filled = Filled with { Clip = clip };
        var size = new Vector2(8);
        switch (kind)
        {
            case 0:
                _shapes.AddRectangle(default, Middle, size, 0, filled);
                break;
            case 1:
                var gradientOptions = new ShapeGradientOptions
                {
                    End = Vector2.UnitX,
                    StartColor = BlackColor,
                    EndColor = WhiteColor
                };
                var gradient = _shapes.AddGradient(gradientOptions);
                _shapes.AddRectangle(default, Middle, size, 0, filled with { Gradient = gradient });
                break;
            case 2:
            case 3:
            case 4:
                var start = new ShapePathPoint
                {
                    Position = Middle,
                    Width = 4
                };
                var end = new ShapePathPoint
                {
                    Position = Middle + new Vector2(8, 0),
                    Width = kind == 3 ? 6 : 4
                };
                var options = kind == 4 ? CreateDashed(3, 1, ShapeCap.Flat) with { Clip = clip } : filled;
                _shapes.AddPath(default, [start, end], default, options);
                break;
            case 5:
                _shapes.AddLine(default, Middle, Middle + new Vector2(8, 0), 4, CreateDashed(9, 1, ShapeCap.Flat) with { Clip = clip });
                break;
            case 6:
                _shapes.AddRectangle(default, Middle, size, 0, filled with { Blur = 1 });
                break;
            default:
                _shapes.BeginLayer(Half, new ShapeLayerOptions { Clip = clip });
                _shapes.AddRectangle(default, Middle, size, 0, Filled);
                _shapes.EndLayer();
                break;
        }
    }
}
