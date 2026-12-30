// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameView
{
    private const int MaximumRequestBytes = 16;

    public GpuSharedTextures Textures;
    public int NewestFrame;
    public int ShownFrame;
    public int LastFrame;
    public uint UnusedFrames;
    public GameControl Control;

    public readonly bool IsAlive => Textures.IsAlive;

    public readonly GpuTexture Shown => ShownFrame > 0 ? Textures[ShownFrame - 1] : default;

    public void Receive(int index)
    {
        SetUnused(NewestFrame);
        NewestFrame = index + 1;
    }

    public void ShowNewest(in ChildProgram program)
    {
        SetUnused(LastFrame);
        LastFrame = 0;
        if (NewestFrame > 0)
        {
            LastFrame = ShownFrame;
            ShownFrame = NewestFrame;
            NewestFrame = 0;
        }

        for (var i = 0; i < GpuSharedTextures.Count; i++)
        {
            if ((UnusedFrames & (1U << i)) != 0)
            {
                GiveBack(program, i);
            }
        }
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            GpuDevice.WaitIdle();
            Textures.Destroy();
        }

        this = default;
    }

    private void SetUnused(int frame)
    {
        if (frame > 0)
        {
            UnusedFrames |= 1U << (frame - 1);
        }
    }

    private void GiveBack(in ChildProgram program, int index)
    {
        var request = Memory.LocalStack.CreateStringBounded(MaximumRequestBytes);
        _ = request.AppendFormat("free {0}\n"u8, index);
        if (!program.WriteInput(request.AsUtf8()).IsError)
        {
            UnusedFrames &= ~(1U << index);
        }

        request.Destroy();
    }
}
