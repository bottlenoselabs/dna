// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class App
{
    internal const int FramesInFlight = 2;
    private const int RunningHiddenFrameMilliseconds = 16;
    private const int IdleHiddenFrameMilliseconds = 100;
    private const int FailedExitCode = 1;

    private static ArrayBounded<GpuCommandPool> _commandPools;
    private static ArrayFrozen<MemoryStack> _stacks;
    private static ArrayBounded<GpuTexture> _renderTextures;
    private static GpuTimeline _completion;
    private static ulong _submittedCount;
    private static AppFrameState _frame;
    private static long _frameCount;
    private static long _frameTimestamp;
    private static long _firstFrameTimestamp;
    private static TimeSpan _frameTime;
    private static TimeSpan _fixedFrameTime;
    private static FramePacing _pacing;
    private static FrameChanges _changes;
    private static long _frameLimit;
    private static long _firstFrameNumber;
    private static int _exitCode;
    private static bool _hasWindow;
    private static bool _isReplayFailed;
    private static bool _isOtherSizeLogged;
    private static bool _areBudgetsHard;
    private static InputRecording _recording;
    private static InputReplay _replay;
    private static AppReplayView _replayView;
    private static FrameImages _frameImages;
    private static AppSharedState* _sharedState;

    public static bool IsRunning { get; private set; }

    internal static bool IsRunByTests { get; set; }

    public static bool HasWindow => SharedState.HasWindow;

    public static bool IsPlayerDataKept => IsShown && !IsRecordingOrReplaying;

    internal static bool IsShown => SharedState.HasWindow || SharedState.IsShownInStudio;

    public static bool CanQuit => !TargetPlatform.IsBrowser;

    public static bool IsRecordingOrReplaying => SharedState.IsRecordingOrReplaying;

    public static bool IsReplaying => SharedState.IsReplaying;

    public static bool IsSafeMode => SharedState.IsSafeMode;

    private static int FrameIndex => (int)(_submittedCount % FramesInFlight);

    public static bool IsRunningWhileHidden
    {
        get;
        set
        {
            field = value;
            if (IsRunning && _hasWindow)
            {
                Display.SetRunningWhileHidden(value);
            }
        }
    }

    public static bool IsMultiplayer
    {
        get => SharedState.IsMultiplayer;
        internal set => SharedState.IsMultiplayer = value;
    }

    internal static ref InputRecording Recording => ref _recording;

    internal static ulong CompletedCount => _completion.CompletedValue;

    private static TimeSpan StudioFrameTime => TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    internal static int DisplayFrameRate => SharedState.DisplayFrameRate;

    internal static int FrameRateTarget
    {
        get => SharedState.FrameRateTarget;
        set => SharedState.FrameRateTarget = FrameRates.IsTarget(value) ? value : FrameRates.BestPerformance;
    }

    internal static ref AppSharedState SharedState
    {
        get
        {
            unsafe
            {
                if (_sharedState == null)
                {
                    _sharedState = Memory.GetSharedState<AppSharedState>("App"u8, out _);
                }

                return ref *_sharedState;
            }
        }
    }

    public static int Run<TApp>(scoped in AppOptions options)
        where TApp : IApp
    {
        if (IsRunning)
        {
            Checks.Fail("The game is already running."u8);
            return FailedExitCode;
        }

        if (SafeModeQuestion.TryAsk(options))
        {
            return 0;
        }

        Span<byte> spareStack = stackalloc byte[Process.SpareStackBytes];
        Process.KeepStackForACrash(spareStack);
        Process.CatchCrashes();
        var exitCode = InitializeAndRun<TApp>(options);
        Process.KeepStackForACrash(default);
        SafeModeQuestion.Forget();
        return exitCode;
    }

    private static int InitializeAndRun<TApp>(scoped in AppOptions options)
        where TApp : IApp
    {
        var result = Initialize(options);
        if (result.IsError)
        {
            Shutdown();
            return Fail(result.Error);
        }

        IsRunning = true;
        var isRun = _hasWindow ? RunWithWindow<TApp>() : RunWithoutWindow<TApp>();
        if (_frame.Number != 0)
        {
            AbandonFrame();
        }

        var isOverHardBudgets = _areBudgetsHard && Profiler.CountBlocksOverHardBudgets() > 0;
        var exitCode = _isReplayFailed || isOverHardBudgets ? FailedExitCode : _exitCode;
        Shutdown();
        IsRunning = false;
        if (!isRun)
        {
            exitCode = Fail(new Error(ErrorCode.NativeFunctionFailed, "The operating system couldn't start a thread for the game."u8));
        }
        else if (_exitCode != 0)
        {
            SafeModeQuestion.AskInANewProcess();
        }

        return exitCode;
    }

    public static bool BeginFrame(out AppFrame frame)
    {
        Profiler.MarkFrame();
        Profiler.Begin("App.BeginFrame"u8);
        var isBegun = TryBeginFrame(out frame);
        Profiler.End();
        return isBegun;
    }

    public static void WaitForInput(TimeSpan longest)
    {
        if (!IsRunning || _frame.Number != 0)
        {
            Checks.Fail("App.WaitForInput goes between two frames, after the End of the first."u8);
            return;
        }

        var isRepeatable = _frameLimit > 0 || _fixedFrameTime > TimeSpan.Zero || _replay.IsAlive;
        if (_hasWindow && !isRepeatable)
        {
            _changes.WaitForNext(longest);
        }
    }

    internal static ref AppFrameState GetFrame(long number)
    {
        if (number == 0 || number != _frame.Number)
        {
            Checks.Fail("A frame was used after it was ended, or before it was begun."u8);
            return ref Unsafe.NullRef<AppFrameState>();
        }

        return ref _frame;
    }

    internal static MemoryStack GetStack(long number)
    {
        ref var frame = ref GetFrame(number);
        if (Unsafe.IsNullRef(ref frame))
        {
            return default;
        }

        ref var stack = ref _stacks[FrameIndex];
        if (!stack.IsAlive)
        {
            stack = MemoryStack.Create(Memory.Allocator);
        }

        return stack;
    }

    internal static void EndFrame(long number)
    {
        Profiler.Begin("App.EndFrame"u8);
        SubmitFrame(number);
        Profiler.End();
    }

    private static bool TryBeginFrame(out AppFrame frame)
    {
        frame = default;
        if (!IsRunning)
        {
            Checks.Fail("A frame was begun while no game is running."u8);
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

        if (_hasWindow && TargetPlatform.IsBrowser)
        {
            _ = Display.PumpEvents();
        }

        _changes.BeginFrame(Display.ChangeCount);

        if (_hasWindow && (Display.IsQuitRequested || Display.Window.IsCloseRequested))
        {
            return false;
        }

        var frameNumber = _frameCount - _firstFrameNumber + 2;
        if (StopSignals.IsRequested)
        {
            Log.Info("The game stops after frame {0}, because it was asked to with Ctrl+C or a signal to end."u8, frameNumber - 1);
            return false;
        }

        if (StudioView.IsAbandoned)
        {
            Log.Info("The game stops after frame {0}, because DNA Studio, which showed it, has closed."u8, frameNumber - 1);
            return false;
        }

        if (_frameLimit > 0 && frameNumber > _frameLimit)
        {
            return false;
        }

        if (_replay.IsAlive && (frameNumber > _replay.FrameCount || _isReplayFailed))
        {
            return false;
        }

        HotReload.Poll();
        GpuShaderReloads.Poll();
        GpuTextureReloads.Poll();
        Audio.Poll();
        if (!IsRecordingOrReplaying)
        {
            GameLibrary.SwapWhenBuilt();
        }

        var swapchainFrame = _hasWindow && Display.Window.IsVisible ? AcquireSwapchainFrame() : default;
        if (_hasWindow && !swapchainFrame.IsAcquired)
        {
            WaitForHiddenFrame();
        }

        if (StudioView.IsAlive)
        {
            WaitForStudioFrame();
        }

        StudioConnection.ReadRequests();
        var elapsedTime = MeasureElapsedTime();
        if (_replay.IsAlive)
        {
            var read = _replay.ReadFrame(frameNumber, FindWidgetPosition(), ref elapsedTime);
            WantNewWidget();
            Multiplayer.MatchReplay.BeginFrame(frameNumber);
            if (!read.IsError)
            {
                read = MatchReplaySize(swapchainFrame);
            }

            if (read.IsError)
            {
                Log.Write(LogLevel.Error, "The replay stops at frame {0}: {1}"u8, frameNumber, read.Error);
                _isReplayFailed = true;
            }
        }

        if (_recording.IsAlive && !_recording.BeginFrame(frameNumber, elapsedTime))
        {
            StopRecording();
        }

        Memory.BeginFrame();
        GpuMemoryInfo.MeasureBudget();
        MemoryWarnings.LogNewlyOverBudget();
        var frameIndex = FrameIndex;
        var commandPool = _commandPools[frameIndex];
        commandPool.Reset();
        if (_stacks[frameIndex].IsAlive)
        {
            _stacks[frameIndex].Clear();
        }

        _frame = new AppFrameState
        {
            Number = ++_frameCount,
            ElapsedTime = elapsedTime,
            Commands = commandPool.Begin(),
            SwapchainFrame = swapchainFrame,
            RenderTarget = GetRenderTarget(swapchainFrame, frameIndex),
            IsStateChecked = _recording.IsAlive || _replay.IsAlive
        };
        Input.BeginFrame();
        if (_recording.IsAlive)
        {
            var renderTarget = _frame.RenderTarget;
            var hasImage = renderTarget.IsAlive;
            _recording.WriteSize(hasImage ? renderTarget.Width : 0, hasImage ? renderTarget.Height : 0);
            _recording.WriteNewEvents();
            _recording.Flush();
        }

        frame = new AppFrame(_frameCount);
        return true;
    }

    private static void SubmitFrame(long number)
    {
        if (number == 0 || number != _frame.Number)
        {
            Checks.Fail("A frame was ended twice, or before it was begun."u8);
            return;
        }

        _frame.Number = 0;
        if (_replayView.IsAlive && _frame.SwapchainFrame.IsAcquired)
        {
            _replayView.Draw(
                _frame.Commands,
                _frame.RenderTarget,
                _frame.SwapchainFrame.RenderTarget);
        }

        _frame.Commands.End();
        _submittedCount++;
        if (_frame.SwapchainFrame.IsAcquired)
        {
            GpuDevice.SubmitAndPresent(
                _frame.Commands,
                _frame.SwapchainFrame,
                _completion,
                _submittedCount,
                _pacing.MinimumFrameTime);
        }
        else
        {
            GpuDevice.Submit(_frame.Commands, _completion, _submittedCount);
        }

        StudioView.Submit(_submittedCount);
        var automationFrame = number - _firstFrameNumber + 1;
        if (_recording.IsAlive && _frame.IsStateHashed)
        {
            _recording.WriteState(_frame.StateHash);
        }

        if (_replay.IsAlive)
        {
            CheckReplayState(automationFrame);
        }

        if (_hasWindow)
        {
            Display.WakeToChange();
        }

        if (_frameImages.IsDue(automationFrame) && _frame.RenderTarget.IsAlive)
        {
            WriteImage(automationFrame);
        }
    }

    private static bool RunWithWindow<TApp>()
        where TApp : IApp
    {
        Display.SetRunningWhileHidden(IsRunningWhileHidden);
        return Display.RunApp(&RunThread<TApp>);
    }

    private static bool RunWithoutWindow<TApp>()
        where TApp : IApp
    {
        RunThread<TApp>();
        return true;
    }

    private static GpuTexture GetRenderTarget(GpuSwapchainFrame swapchainFrame, int frameIndex)
    {
        if (_renderTextures.IsAlive)
        {
            if (_replay.IsWithoutImage)
            {
                return default;
            }

            var renderTexture = _renderTextures[frameIndex];
            return StudioView.IsAlive ? StudioView.TakeTarget(renderTexture) : renderTexture;
        }

        return swapchainFrame.IsAcquired ? swapchainFrame.RenderTarget : default;
    }

    private static void RunThread<TApp>()
        where TApp : IApp
    {
        _exitCode = TApp.Run();
    }

    private static int Fail(in Error error)
    {
        Log.Write(LogLevel.Error, "The game couldn't start: {0}"u8, error);
        SafeModeQuestion.AskInANewProcess();
        return FailedExitCode;
    }

    private static Result Initialize(scoped in AppOptions options)
    {
        Span<byte> rawArguments = stackalloc byte[Process.MaximumArgumentsLength];
        var rawArgumentsLength = Process.ReadArguments(rawArguments);
        if (rawArgumentsLength < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "The command line is longer than {0} bytes."u8, Process.MaximumArgumentsLength);
        }

        var appArguments = Files.GetAppArguments(rawArguments[..rawArgumentsLength]);
        var commandLineRead = AppCommandLine.Read(appArguments, out var commandLine);
        if (commandLineRead.IsError)
        {
            return commandLineRead.Error;
        }

        var idSet = Files.SetGameId(options.Id);
        if (idSet.IsError)
        {
            return idSet.Error;
        }

        _hasWindow = options.HasWindow && !commandLine.IsWithoutWindow && !commandLine.IsShownInStudio;
        if (_hasWindow)
        {
            LogFiles.Start(options.Version);
        }

        var isPlayedByAPerson = SafeModeQuestion.IsPlayedByAPerson(
            options,
            commandLine,
            _hasWindow,
            Assets.HasRaw());
        SafeModeQuestion.Prepare(isPlayedByAPerson, commandLine.IsSafeMode);
        SharedState.IsSafeMode = commandLine.IsSafeMode;
        Log.IsReadByAProgram = commandLine.IsStartedByStudio;

        if (!commandLine.UnknownArgument.IsEmpty && !IsRunByTests)
        {
            return Error.Create(ErrorCode.NotParsed, "The command line's '{0}' isn't an option that DNA knows."u8, commandLine.UnknownArgument);
        }

        var frameTime = commandLine.HasFrameTime ? commandLine.FrameTime : options.Automation.FrameTime;
        if (frameTime < TimeSpan.Zero)
        {
            return Error.Create(ErrorCode.OutOfRange, "A frame's time can't be less than 0, and the options ask for {0} ms."u8, frameTime.TotalMilliseconds);
        }

        var frameCount = commandLine.HasFrameCount ? commandLine.FrameCount : options.Automation.FrameCount;
        if (frameCount < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "The number of frames to run can't be less than 0, and the options ask for {0}."u8, frameCount);
        }

        _fixedFrameTime = frameTime;
        _frameLimit = frameCount;
        _firstFrameNumber = _frameCount + 1;
        var jobsOptions = options.Jobs;
        jobsOptions.WorkerThreadCount = commandLine.WorkerThreadCount ?? jobsOptions.WorkerThreadCount;
        var modulesOptions = new ModulesOptions
        {
            Memory = options.Memory,
            Jobs = jobsOptions,
            HasWindow = _hasWindow,
            HasSound = _hasWindow || commandLine.IsShownInStudio,
            Window = new WindowOptions
            {
                Title = options.Title,
                Width = options.Width,
                Height = options.Height
            },
            SwapchainFormat = options.SwapchainFormat,
            IsWithoutGpu = commandLine.IsWithoutGpu
        };
        var result = Modules.Initialize(modulesOptions);
        if (result.IsError)
        {
            return result.Error;
        }

        Profiler.SetFrameTimeBudget(options.FrameTimeBudget);
        _areBudgetsHard = commandLine.AreBudgetsHard || options.Automation.AreBudgetsHard;
        if (_areBudgetsHard)
        {
            Profiler.Start();
        }

        result = StopSignals.Initialize();
        if (result.IsError)
        {
            return result.Error;
        }

        var replayInput = commandLine.ReplayInput.IsEmpty ? options.Automation.ReplayInput : commandLine.ReplayInput;
        if (!replayInput.IsEmpty)
        {
            result = InputReplay.Create(replayInput, out _replay);
            if (result.IsError)
            {
                return result.Error;
            }

            Multiplayer.MatchReplay = MultiplayerReplay.Create(_replay.Text);
            Input.BeginReplay();
        }

        var recordInput = commandLine.RecordInput.IsEmpty ? options.Automation.RecordInput : commandLine.RecordInput;
        if (!recordInput.IsEmpty)
        {
            result = InputRecording.Create(recordInput, out _recording);
            if (result.IsError)
            {
                return result.Error;
            }
        }

        result = Multiplayer.ChooseMatch(commandLine);
        if (result.IsError)
        {
            return result.Error;
        }

        StudioConnection.Initialize(commandLine.IsStartedByStudio);
        SharedState.HasWindow = _hasWindow;
        SharedState.IsShownInStudio = commandLine.IsShownInStudio;
        SharedState.IsRecordingOrReplaying = _recording.IsAlive || _replay.IsAlive;
        SharedState.IsReplaying = _replay.IsAlive;
        Display.Settings.IsReplaying = _replay.IsAlive;
        if (_hasWindow && _replay.IsAlive)
        {
            Display.RefuseFullScreen();
        }

        result = CreateFrameObjects(options.FrameMemoryGpuBytes);
        if (result.IsError)
        {
            return result.Error;
        }

        var imageInterval = commandLine.HasImageInterval ? commandLine.ImageInterval : options.Automation.ImageInterval;
        if (imageInterval < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "The number of frames between images can't be less than 0, and the options ask for {0}."u8, imageInterval);
        }

        if (_hasWindow && (!_replay.IsAlive || TargetPlatform.IsBrowser))
        {
            return Result.Success;
        }

        if (commandLine.IsShownInStudio)
        {
            if (options.SwapchainFormat != GpuSharedTextures.Format)
            {
                return new Error(ErrorCode.NotSupported, "DNA Studio can only show a game whose SwapchainFormat is Bgra8Srgb."u8);
            }

            result = StudioView.Initialize();
            if (result.IsError)
            {
                return result.Error;
            }
        }

        result = CreateRenderTextures(
            StudioView.IsAlive ? StudioView.First.Width : options.Width,
            StudioView.IsAlive ? StudioView.First.Height : options.Height,
            options.SwapchainFormat,
            out _renderTextures);
        if (result.IsError)
        {
            return result.Error;
        }

        if (_hasWindow)
        {
            return AppReplayView.Create(options.SwapchainFormat, out _replayView);
        }

        var imageFolder = commandLine.ImageFolder.IsEmpty ? options.Automation.ImageFolder : commandLine.ImageFolder;
        if (imageFolder.IsEmpty || !FrameImages.IsPossible(_hasWindow))
        {
            return Result.Success;
        }

        return FrameImages.Create(imageFolder, imageInterval, _renderTextures[0], out _frameImages);
    }

    private static Vector2? FindWidgetPosition()
    {
        if (_replay.HasWidget && Ui.TryGetWantedPosition(out var position))
        {
            return position;
        }

        return null;
    }

    private static void WantNewWidget()
    {
        if (!_replay.TryTakeNewWidget(out var names))
        {
            return;
        }

        var id = 0u;
        while (InputWidgetNames.TryTake(ref names, out var name, out var number))
        {
            id = name.IsEmpty ? Ui.GetIdIn(id, number) : Ui.GetIdIn(id, name);
        }

        Ui.Want(id);
    }

    private static Result MatchReplaySize(GpuSwapchainFrame swapchainFrame)
    {
        if (!_replay.HasSize || _replay.IsWithoutImage)
        {
            return Result.Success;
        }

        if (!_renderTextures.IsAlive)
        {
            LogOtherSize(swapchainFrame);
            return Result.Success;
        }

        var last = _renderTextures[0];
        if (last.Width == _replay.Width && last.Height == _replay.Height)
        {
            return Result.Success;
        }

        GpuDevice.WaitIdle();
        var created = CreateRenderTextures(
            _replay.Width,
            _replay.Height,
            last.Format,
            out var renderTextures);
        if (created.IsError)
        {
            DestroyRenderTextures(renderTextures);
            return created.Error;
        }

        DestroyRenderTextures(_renderTextures);
        _renderTextures = renderTextures;
        return Result.Success;
    }

    private static void LogOtherSize(GpuSwapchainFrame swapchainFrame)
    {
        if (_isOtherSizeLogged || !swapchainFrame.IsAcquired)
        {
            return;
        }

        var width = swapchainFrame.RenderTarget.Width;
        var height = swapchainFrame.RenderTarget.Height;
        if (width == _replay.Width && height == _replay.Height)
        {
            return;
        }

        _isOtherSizeLogged = true;
        Log.Write(LogLevel.Warning, "The replay can differ, because the window's image is {0} by {1} pixels, and the recording's was {2} by {3}. Outside of a browser, it has the recording's size."u8, width, height, _replay.Width, _replay.Height);
    }

    private static void DestroyRenderTextures(ArrayBounded<GpuTexture> renderTextures)
    {
        if (!renderTextures.IsAlive)
        {
            return;
        }

        foreach (ref readonly var renderTexture in renderTextures.AsSpan())
        {
            renderTexture.Destroy();
        }

        renderTextures.Destroy();
    }

    private static Result CreateRenderTextures(
        int width,
        int height,
        GpuFormat format,
        out ArrayBounded<GpuTexture> renderTextures)
    {
        renderTextures = ArrayBounded.Create<GpuTexture>(Memory.Allocator, FramesInFlight);
        if (!renderTextures.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the game's images."u8);
        }

        for (var i = 0; i < FramesInFlight; i++)
        {
            var renderTexture = GpuDevice.CreateRenderTexture(width, height, format);
            if (renderTexture.IsError)
            {
                return renderTexture.Error;
            }

            _ = renderTextures.Add(renderTexture.Value);
        }

        return Result.Success;
    }

    private static Result CreateFrameObjects(long frameMemoryGpuBytes)
    {
        var completion = GpuDevice.CreateTimeline();
        if (completion.IsError)
        {
            return completion.Error;
        }

        _completion = completion.Value;
        _commandPools = ArrayBounded.Create<GpuCommandPool>(Memory.Allocator, FramesInFlight);
        _stacks = ArrayFrozen.Create<MemoryStack>(Memory.Allocator, FramesInFlight);
        if (!_commandPools.IsAlive || !_stacks.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the game's frames."u8);
        }

        for (var i = 0; i < FramesInFlight; i++)
        {
            var commandPool = GpuDevice.CreateCommandPool(frameMemoryGpuBytes);
            if (commandPool.IsError)
            {
                return commandPool.Error;
            }

            _ = _commandPools.Add(commandPool.Value);
        }

        return Result.Success;
    }

    private static GpuSwapchainFrame AcquireSwapchainFrame()
    {
        ref var shared = ref SharedState;
        shared.DisplayFrameRate = Display.ReadFrameRate();
        _pacing = FramePacing.Create(shared.FrameRateTarget, shared.DisplayFrameRate);
        Display.WaitForRefreshes(_pacing, _frameTimestamp);
        Display.Window.GetSizeInPixels(out var width, out var height);
        return GpuDevice.Acquire(width, height);
    }

    private static TimeSpan MeasureElapsedTime()
    {
        _frameTimestamp = Stopwatch.GetTimestamp();
        if (_firstFrameTimestamp == 0)
        {
            _firstFrameTimestamp = _frameTimestamp;
        }

        if (_fixedFrameTime > TimeSpan.Zero)
        {
            return _fixedFrameTime;
        }

        var lastFrameTime = _frameTime;
        _frameTime = Stopwatch.GetElapsedTime(_firstFrameTimestamp, _frameTimestamp);
        return _frameTime - lastFrameTime;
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

    private static void WaitForStudioFrame()
    {
        while (StudioFrameTime - Stopwatch.GetElapsedTime(_frameTimestamp) > TimeSpan.FromMilliseconds(1))
        {
            StudioView.SendFinished(CompletedCount);
            Thread.Sleep(1);
        }
    }

    private static void WriteImage(long frame)
    {
        _completion.Wait(_submittedCount);
        var written = _frameImages.Write(frame, _frame.RenderTarget);
        if (written.IsError)
        {
            Log.Write(LogLevel.Error, "The game's images stop here, because frame {0}'s couldn't be written: {1}"u8, frame, written.Error);
            _frameImages.Destroy();
        }
    }

    private static void CheckReplayState(long frame)
    {
        if (_isReplayFailed || !_replay.TryGetStateHash(frame, out var recordedHash))
        {
            return;
        }

        if (!_frame.IsStateHashed)
        {
            Log.Write(LogLevel.Error, "The replay stops at frame {0}, because the game added nothing to the frame's state hash, and the recording has one."u8, frame);
            _isReplayFailed = true;
        }
        else if (_frame.StateHash != recordedHash)
        {
            Log.Write(LogLevel.Error, "The replay stops at frame {0}, because the game's state differs from the recording's: its hash is {1:x16}, not {2:x16}."u8, frame, _frame.StateHash, recordedHash);
            _isReplayFailed = true;
        }
    }

    private static void StopRecording()
    {
        if (!_recording.Destroy())
        {
            Log.Write(LogLevel.Error, "The input recording couldn't be written, so it stops here."u8);
        }
    }

    private static void AbandonFrame()
    {
        _frame.Number = 0;
        _frame.Commands.Abandon();
        _frame.SwapchainFrame.Release();
    }

    private static void DestroyStacks()
    {
        if (!_stacks.IsAlive)
        {
            return;
        }

        foreach (var stack in _stacks)
        {
            stack.Destroy();
        }

        _stacks.Destroy();
    }

    private static void Shutdown()
    {
        GpuDevice.WaitIdle();
        _commandPools.Destroy();
        DestroyStacks();
        _renderTextures.Destroy();
        _replayView.Destroy();
        _frameImages.Destroy();
        _replay.Destroy();
        Multiplayer.MatchReplay = default;
        StopRecording();
        SharedState.HasWindow = false;
        SharedState.IsShownInStudio = false;
        SharedState.IsRecordingOrReplaying = false;
        SharedState.IsReplaying = false;
        SharedState.IsSafeMode = false;
        Log.IsReadByAProgram = false;
        StudioConnection.Shutdown();
        StudioView.Shutdown();
        StopSignals.Shutdown();
        Modules.Shutdown();
        _commandPools = default;
        _stacks = default;
        _renderTextures = default;
        _completion = default;
        _submittedCount = 0;
        _frame = default;
        _frameTimestamp = 0;
        _firstFrameTimestamp = 0;
        _frameTime = default;
        _fixedFrameTime = default;
        _changes = default;
        _frameLimit = 0;
        _firstFrameNumber = 0;
        _isReplayFailed = false;
        _isOtherSizeLogged = false;
    }
}
