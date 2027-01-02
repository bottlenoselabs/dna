// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct DrawMixedGame : IApp
{
    public static int DrawnCountInTheNextDraw { get; private set; }

    public static int Run()
    {
        DrawingTest.Reset();
        _ = App.BeginFrame(out var frame);
        var drawing = new DrawingTest
        {
            Number = 1,
            ClearColor = frame.MemoryCpu.CreateArrayFrozen<Color>(1)
        };
        frame.Draw(drawing);
        _ = App.BeginFrame(out frame);
        frame.EndUpdate();
        frame.BeginDraw();
        DrawnCountInTheNextDraw = DrawingTest.DrawnFrames.Count;
        frame.End();
        return 0;
    }
}
