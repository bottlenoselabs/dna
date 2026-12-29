// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameConnection
{
    private const int LineCapacity = 1024;

    public LineBuffer Lines;
    public GameClockState State;
    public GameFrameAnswer Frame;
    public long StepCount;
    public long FrameStepCount;
    public TimeSpan Time;
    public bool IsWaiting;

    public readonly bool IsAlive => Lines.IsAlive;

    public readonly bool CanPause => State is GameClockState.Playing or GameClockState.Paused;

    public static GameConnection Create()
    {
        return new GameConnection { Lines = LineBuffer.Create(LineCapacity) };
    }

    public void Destroy()
    {
        Lines.Destroy();
        this = new GameConnection
        {
            Frame = Frame,
            FrameStepCount = FrameStepCount
        };
    }
}
