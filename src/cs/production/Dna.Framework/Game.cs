// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Game
{
    private const int FramesInFlight = 2;
    private const int RunningHiddenFrameMilliseconds = 16;
    private const int IdleHiddenFrameMilliseconds = 100;

    private static ArrayFixed<GpuCommandPool> _commandPools;
    private static GpuTimeline _completion;
    private static ulong _submittedCount;
    private static GameFrameState _frame;
    private static long _frameCount;
    private static long _frameTimestamp;

    public static bool IsStarted { get; private set; }

    public static Window Window { get; private set; }

    public static bool IsRunningWhileHidden
    {
        get;
        set
        {
            field = value;
            if (IsStarted)
            {
                Platform.SetRunningWhileHidden(value);
            }
        }
    }

    public static Result Start(scoped in GameOptions options)
    {
        if (IsStarted)
        {
            Checks.Fail("The game is already started: stop it before starting it again."u8);
            return Result.Success;
        }

        if (Memory.IsInitialized || Platform.IsInitialized || Gpu.IsInitialized)
        {
            return new Error(ErrorCode.NotSupported, "The game initializes the memory, the platform and the GPU itself, and one of them already is."u8);
        }

        var result = Initialize(options);
        if (result.IsError)
        {
            Shutdown();
            return result.Error;
        }

        Platform.SetRunningWhileHidden(IsRunningWhileHidden);
        IsStarted = true;
        return Result.Success;
    }

    public static void Stop()
    {
        if (!IsStarted)
        {
            return;
        }

        if (_frame.Number != 0)
        {
            AbandonFrame();
        }

        Shutdown();
        IsStarted = false;
    }

    public static bool BeginFrame(out GameFrame frame)
    {
        frame = default;
        if (!IsStarted)
        {
            Checks.Fail("A frame was begun before the game was started, or after it was stopped."u8);
            return false;
        }

        if (_frame.Number != 0)
        {
            Checks.Fail("A frame was begun before the last one was ended, so the last one isn't shown."u8);
            AbandonFrame();
        }

        if (_submittedCount >= FramesInFlight)
        {
            _completion.Wait(_submittedCount - FramesInFlight + 1);
        }

        if (!Platform.PumpEvents() || Window.IsCloseRequested)
        {
            return false;
        }

        var swapchainFrame = Window.IsVisible ? Gpu.Acquire() : default;
        if (!swapchainFrame.IsAcquired)
        {
            WaitForHiddenFrame();
        }

        _frameTimestamp = Stopwatch.GetTimestamp();
        Memory.BeginFrame();
        var commandPool = _commandPools[(int)(_submittedCount % FramesInFlight)];
        commandPool.Reset();
        _frame = new GameFrameState { Number = ++_frameCount, Commands = commandPool.Begin(), SwapchainFrame = swapchainFrame };
        frame = new GameFrame(_frameCount);
        return true;
    }

    internal static ref GameFrameState GetFrame(long number)
    {
        if (number == 0 || number != _frame.Number)
        {
            Checks.Fail("A frame was used after it was ended, or before it was begun."u8);
            return ref Unsafe.NullRef<GameFrameState>();
        }

        return ref _frame;
    }

    internal static void EndFrame(long number)
    {
        if (number == 0 || number != _frame.Number)
        {
            Checks.Fail("A frame was ended twice, or before it was begun."u8);
            return;
        }

        _frame.Number = 0;
        _frame.Commands.End();
        _submittedCount++;
        if (_frame.SwapchainFrame.IsAcquired)
        {
            Gpu.SubmitAndPresent(_frame.Commands, _frame.SwapchainFrame, _completion, _submittedCount);
        }
        else
        {
            Gpu.Submit(_frame.Commands, _completion, _submittedCount);
        }
    }

    private static Result Initialize(scoped in GameOptions options)
    {
        var result = Memory.Initialize(options.Memory);
        if (result.IsError)
        {
            return result.Error;
        }

        result = Platform.Initialize();
        if (result.IsError)
        {
            return result.Error;
        }

        var window = Window.Create(new WindowOptions { Title = options.Title, Width = options.Width, Height = options.Height });
        if (window.IsError)
        {
            return window.Error;
        }

        Window = window.Value;
        result = Gpu.Initialize(new GpuOptions { Window = Window, SwapchainFormat = options.SwapchainFormat });
        return result.IsError ? result.Error : CreateFrameObjects();
    }

    private static Result CreateFrameObjects()
    {
        var completion = Gpu.CreateTimeline();
        if (completion.IsError)
        {
            return completion.Error;
        }

        _completion = completion.Value;
        _commandPools = ArrayFixed.Create<GpuCommandPool>(Memory.Allocator, FramesInFlight);
        if (!_commandPools.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the game's frames."u8);
        }

        for (var i = 0; i < FramesInFlight; i++)
        {
            var commandPool = Gpu.CreateCommandPool();
            if (commandPool.IsError)
            {
                return commandPool.Error;
            }

            _ = _commandPools.Add(commandPool.Value);
        }

        return Result.Success;
    }

    private static void WaitForHiddenFrame()
    {
        var milliseconds = IsRunningWhileHidden ? RunningHiddenFrameMilliseconds : IdleHiddenFrameMilliseconds;
        var elapsed = (int)Stopwatch.GetElapsedTime(_frameTimestamp).TotalMilliseconds;
        if (elapsed < milliseconds)
        {
            Thread.Sleep(milliseconds - elapsed);
        }
    }

    private static void AbandonFrame()
    {
        _frame.Number = 0;
        _frame.Commands.Abandon();
        _frame.SwapchainFrame.Release();
    }

    private static void Shutdown()
    {
        Gpu.Shutdown();
        _commandPools.Destroy();
        Window.Destroy();
        Platform.Shutdown();
        Memory.Shutdown();
        _commandPools = default;
        _completion = default;
        _submittedCount = 0;
        _frame = default;
        _frameTimestamp = 0;
        Window = default;
    }
}
