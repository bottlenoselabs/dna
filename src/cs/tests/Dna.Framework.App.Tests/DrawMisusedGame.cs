// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct DrawMisusedGame : IApp
{
    public static int DrawnCountAfterWaitIdle { get; private set; }

    public static int Run()
    {
        DrawingTest.Reset();
        _ = App.BeginFrame(out var frame);
        frame.Draw(CreateDrawing(frame, 1, 0));
        frame.Draw(default(DrawingTest));
        frame.End();
        _ = App.BeginFrame(out frame);
        GpuDevice.WaitIdle();
        DrawnCountAfterWaitIdle = DrawingTest.DrawnFrames.Count;
        _ = Assert.Throws<NullReferenceException>(static () => DrawingTest.LastFrame.Commands);
        frame.EndUpdate();
        frame.BeginDraw();
        frame.Draw(default(DrawingTest));
        frame.End();
        _ = App.BeginFrame(out frame);
        frame.Draw(CreateDrawing(frame, 3, 4));
        _ = App.BeginFrame(out frame);
        DrawingTest.UpdatedFrame = 4;
        return 0;
    }

    private static DrawingTest CreateDrawing(
        AppFrame frame,
        long number,
        long waitsForUpdate)
    {
        return new DrawingTest
        {
            Number = number,
            WaitsForUpdate = waitsForUpdate,
            ClearColor = frame.MemoryCpu.CreateArrayFrozen<Color>(1)
        };
    }
}
