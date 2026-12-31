// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class StudioView
{
    private const int AnswerCapacity = 32;

    private static GpuSharedTextures _textures;
    private static ArrayBounded<StudioViewFrame> _frames;
    private static GpuTimeline _finishedFrames;
    private static int _drawnIndex = -1;

    public static bool IsAlive => _textures.IsAlive;

    public static bool IsAbandoned { get; private set; }

    public static GpuTexture First => _textures[0];

    public static Result Initialize(GpuTimeline finishedFrames)
    {
        var opened = GpuSharedTextures.OpenLent(out _textures);
        if (opened.IsError)
        {
            return opened.Error;
        }

        GpuSharedTextures.StopLending();
        _frames = ArrayBounded.Create<StudioViewFrame>(Memory.Allocator, GpuSharedTextures.Count);
        if (!_frames.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left to show the game in DNA Studio."u8);
        }

        for (var i = 0; i < GpuSharedTextures.Count; i++)
        {
            _ = _frames.Add(default);
        }

        _finishedFrames = finishedFrames;
        return Result.Success;
    }

    public static GpuTexture TakeTarget(GpuTexture other)
    {
        for (var i = 0; i < GpuSharedTextures.Count; i++)
        {
            ref var frame = ref _frames[i];
            if (frame.State == StudioViewState.Free)
            {
                frame.State = StudioViewState.Drawn;
                _drawnIndex = i;
                return _textures[i];
            }
        }

        return other;
    }

    public static void Submit(long frameNumber)
    {
        if (_drawnIndex < 0)
        {
            return;
        }

        ref var frame = ref _frames[_drawnIndex];
        frame.State = StudioViewState.Submitted;
        frame.Number = frameNumber;
        _drawnIndex = -1;
    }

    public static void SendFinished()
    {
        if (!IsAlive)
        {
            return;
        }

        var lastFinishedFrame = (long)_finishedFrames.CompletedValue;
        while (TryFindOldestFinished(lastFinishedFrame, out var index))
        {
            var answer = Memory.LocalStack.CreateStringBounded(AnswerCapacity);
            _ = answer.AppendFormat("\nframe {0}\n"u8, index);
            var isSent = !ParentProgram.WriteOutput(answer.AsUtf8()).IsError;
            answer.Destroy();
            _frames[index].State = isSent ? StudioViewState.Sent : StudioViewState.Free;
        }
    }

    public static void GiveBack(ReadOnlySpan<byte> number)
    {
        var isRead = Utf8.ReadInteger(number, out int index) == number.Length && !number.IsEmpty;
        if (IsAlive && isRead && index is >= 0 and < GpuSharedTextures.Count && _frames[index].State == StudioViewState.Sent)
        {
            _frames[index].State = StudioViewState.Free;
        }
    }

    public static void Abandon()
    {
        IsAbandoned = IsAlive;
    }

    public static void Shutdown()
    {
        _textures.Destroy();
        _frames.Destroy();
        _frames = default;
        _finishedFrames = default;
        IsAbandoned = false;
        _drawnIndex = -1;
    }

    internal static bool TryFindOldestFinished(long lastFinishedFrame, out int index)
    {
        index = -1;
        for (var i = 0; i < GpuSharedTextures.Count; i++)
        {
            ref var frame = ref _frames[i];
            var isFinished = frame.State == StudioViewState.Submitted && frame.Number <= lastFinishedFrame;
            if (isFinished && (index < 0 || frame.Number < _frames[index].Number))
            {
                index = i;
            }
        }

        return index >= 0;
    }
}
