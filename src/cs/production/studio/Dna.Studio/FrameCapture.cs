// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct FrameCapture
{
    private const int MaximumNameBytes = 256;

    public GpuTexture Picture;
    public StringBounded GameName;
    public DateTime Time;
    public long StepCount;
    public FrameCaptureStatus Status;
    public bool IsRemoveAsked;

    public readonly bool IsAlive => GameName.IsAlive;

    public static FrameCapture Create()
    {
        return new FrameCapture { GameName = StringBounded.Create(Memory.Allocator, MaximumNameBytes) };
    }

    public void Destroy()
    {
        Picture.Destroy();
        GameName.Destroy();
        this = default;
    }
}
