// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Game
{
    private const int FramesInFlight = 2;
    private const int MillisecondsBetweenAcquires = 10;

    private static ArrayFixed<GpuCommandPool> _commandPools;
    private static GpuTimeline _completion;
    private static ulong _submittedCount;
    private static GameFrame _frame;
    private static bool _isInFrame;

    public static bool IsStarted { get; private set; }

    public static Window Window { get; private set; }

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

        IsStarted = true;
        return Result.Success;
    }

    public static void Stop()
    {
        if (!IsStarted)
        {
            return;
        }

        if (_isInFrame)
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

        if (_isInFrame)
        {
            Checks.Fail("A frame was begun before the last one was ended with Game.EndFrame, so the last one isn't shown."u8);
            AbandonFrame();
        }

        if (_submittedCount >= FramesInFlight)
        {
            _completion.Wait(_submittedCount - FramesInFlight + 1);
        }

        if (!AcquireFrame(out var swapchainFrame))
        {
            return false;
        }

        Memory.BeginFrame();
        var commandPool = _commandPools[(int)(_submittedCount % FramesInFlight)];
        commandPool.Reset();
        _frame = new GameFrame(commandPool.Begin(), swapchainFrame);
        _isInFrame = true;
        frame = _frame;
        return true;
    }

    public static void EndFrame()
    {
        if (!_isInFrame)
        {
            Checks.Fail("A frame was ended that wasn't begun with Game.BeginFrame."u8);
            return;
        }

        _isInFrame = false;
        _frame.Commands.End();
        _submittedCount++;
        Gpu.SubmitAndPresent(_frame.Commands, _frame.SwapchainFrame, _completion, _submittedCount);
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

    private static bool AcquireFrame(out GpuSwapchainFrame frame)
    {
        frame = default;
        while (Platform.PumpEvents() && !Window.IsCloseRequested)
        {
            frame = Gpu.Acquire();
            if (frame.IsAcquired)
            {
                return true;
            }

            Thread.Sleep(MillisecondsBetweenAcquires);
        }

        return false;
    }

    private static void AbandonFrame()
    {
        _isInFrame = false;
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
        Window = default;
    }
}
