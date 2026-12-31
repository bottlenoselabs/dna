// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Examples.Swarm;

internal struct FrameTime
{
    private const int FontPixelsPerScreen = 720;
    private const int TextCapacity = 256;

    private static readonly Vector2 PanelPosition = new(16, 16);
    private static readonly Vector2 PanelPadding = new(12, 8);
    private static readonly Color PanelColor = Color.FromHex("#16181de0"u8);
    private static readonly Color TextColor = Color.FromHex("#ffffff"u8);

    private int _frameCount;
    private long _startTicks;
    private double _milliseconds;

    public bool IsInOrder { get; private set; }

    public void Add()
    {
        if (_startTicks == 0)
        {
            _startTicks = Stopwatch.GetTimestamp();
            return;
        }

        _frameCount++;
        _milliseconds = Math.Round(Stopwatch.GetElapsedTime(_startTicks).TotalMilliseconds / _frameCount, 2);
    }

    public void SwitchWay()
    {
        this = new FrameTime { IsInOrder = !IsInOrder };
    }

    public readonly void WriteToLog()
    {
        Log.Info("Each frame was drawn {0}, and took {1} ms on average"u8, GetWay(IsInOrder), _milliseconds);
    }

    public readonly UiFrameDrawer CreateFrameDrawer(in AppFrame frame, GpuTexture renderTarget)
    {
        Ui.BeginFrame(
            renderTarget.Width,
            renderTarget.Height,
            Math.Max(1, (int)MathF.Round((float)renderTarget.Height / FontPixelsPerScreen)),
            frame.ElapsedTime);
        var text = frame.MemoryCpu.CreateStringBounded(TextCapacity);
        _ = text.AppendFormat("Drawn {0}: {1:F2} ms a frame\n"u8, GetWay(IsInOrder), _milliseconds);
        _ = text.AppendFormat("Press Space to draw {0}"u8, GetWay(!IsInOrder));
        var panel = new UiRectangle
        {
            Position = PanelPosition,
            Size = Ui.MeasureText(text) + (PanelPadding * 2)
        };
        Ui.AddRectangle(panel, PanelColor);
        Ui.AddText(PanelPosition + PanelPadding, text, TextColor);
        return Ui.CreateFrameDrawer(frame.MemoryGpu);
    }

    private static StringSpan GetWay(bool isInOrder)
    {
        return isInOrder ? "after its update"u8 : "beside the next update"u8;
    }
}
