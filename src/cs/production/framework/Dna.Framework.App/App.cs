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

    private static ArrayFrozen<AppFrameState> _frames;
    private static ArrayFrozen<AppFrameMemory> _frameMemories;
    private static MemoryBudget _keptFramesBudget;
    private static MemoryAllocator _keptFramesAllocator;
    private static GpuTimeline _finishedFrames;
    private static long _frameNumber;
    private static bool _isFrameBegun;
    private static long _drawnFrameNumber;
    private static long _frameTimestamp;
    private static long _firstFrameTimestamp;
    private static TimeSpan _frameTime;
    private static TimeSpan _fixedFrameTime;
    private static FramePacing _pacing;
    private static FrameChanges _changes;
    private static long _frameLimit;
    private static int _exitCode;
    private static bool _hasWindow;
    private static bool _isReplayFailed;
    private static bool _isOtherSizeLogged;
    private static bool _areBudgetsHard;
    private static InputRecording _recording;
    private static InputReplay _replay;
    private static AppReplayView _replayView;
    private static FrameImages _frameImages;
    private static WorldFile _worldFile;
    private static bool _isWorldFileMissing;
    private static AppSharedState* _sharedState;

    public static bool IsRunning { get; private set; }

    private static int FrameMemoryCount => FramesInFlight + (Profiler.IsEnabled ? ProfilerFrames.Length : 0);

    internal static bool IsRunByTests { get; set; }

    public static bool HasWindow => SharedState.HasWindow;

    public static bool IsPlayerDataKept => File.IsPlayerDataKept;

    public static bool CanQuit => !TargetPlatform.IsBrowser;

    public static bool IsRecordingOrReplaying => SharedState.IsRecordingOrReplaying;

    public static bool IsReplaying => SharedState.IsReplaying;

    public static bool IsSafeMode => File.IsSafeMode;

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

    public static bool IsMultiplayer => Multiplayer.IsInMatch;

    internal static long LastFinishedFrame => (long)_finishedFrames.CompletedValue;

    private static TimeSpan StudioFrameTime => TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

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
        var isOverHardBudgets = _areBudgetsHard && Profiler.CountBlocksOverHardBudgets() > 0;
        if (_worldFile.IsAlive)
        {
            Log.Error("The world file wasn't written, because the game ended before its last frame."u8);
            _isWorldFileMissing = true;
        }

        var exitCode = _isReplayFailed || isOverHardBudgets || _isWorldFileMissing ? FailedExitCode : _exitCode;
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
        MarkFrame();
        Profiler.Begin("App.BeginFrame"u8);
        var isBegun = TryBeginFrame(out frame);
        Profiler.End();
        if (isBegun)
        {
            ReadGpuTimes();
        }
        else
        {
            Jobs.WaitForDraw();
        }

        return isBegun;
    }

    [EndsRef]
    public static void UpdateClock(ref StepClock clock)
    {
        StudioConnection.Update(ref clock);
        DevUi.Update(ref clock);
        StudioSelection.Update(clock);
    }

    public static void WaitForInput(TimeSpan longest)
    {
        if (!IsRunning || _isFrameBegun)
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
        if (!IsBegun(number))
        {
            Checks.Fail("A frame was used after it was ended, or before it was begun."u8);
            return ref Unsafe.NullRef<AppFrameState>();
        }

        return ref GetRecord(number);
    }

    internal static ref AppFrameState GetDrawnFrame(long number)
    {
        if (number == 0 || Volatile.Read(ref _drawnFrameNumber) != number)
        {
            Checks.Fail("A DrawFrame was used after its Draw returned."u8);
            return ref Unsafe.NullRef<AppFrameState>();
        }

        return ref GetRecord(number);
    }

    internal static MemoryStack GetStack(ref AppFrameState frame)
    {
        if (Unsafe.IsNullRef(ref frame))
        {
            return default;
        }

        ref var memory = ref _frameMemories[frame.MemoryIndex];
        if (!memory.Stack.IsAlive)
        {
            memory.Stack = MemoryStack.Create(GetFrameAllocator(frame.MemoryIndex));
        }

        return memory.Stack;
    }

    internal static void EndUpdate(long number)
    {
        if (!IsBegun(number) || Jobs.CurrentStage != FrameStage.Update)
        {
            Checks.Fail("A frame's update was ended twice, or after the frame was ended."u8);
            return;
        }

        Jobs.EnterStage(FrameStage.None);
        Profiler.EndStage(ProfilerStage.Update);
    }

    internal static void BeginDraw(long number)
    {
        if (!IsBegun(number) || Jobs.CurrentStage != FrameStage.None)
        {
            Checks.Fail("A frame began to draw before its EndUpdate, twice, or after the frame was ended."u8);
            return;
        }

        FinishLastDraw(number);
        Jobs.EnterStage(FrameStage.Draw);
        Profiler.BeginStage(ProfilerStage.Draw);
    }

    internal static void DrawFrame<TDraw>(long number, in TDraw draw)
        where TDraw : unmanaged, IDrawJob
    {
        if (!IsBegun(number) || Jobs.CurrentStage == FrameStage.Draw)
        {
            Checks.Fail("A frame's Draw was called twice, after its BeginDraw, or after the frame was ended."u8);
            return;
        }

        Profiler.Begin("App.EndFrame"u8);
        ref var frame = ref GetFrame(number);
        frame.DrawBudgetShare = TDraw.BudgetShare;
        var kept = GetStack(ref frame).CreateArrayFrozen<TDraw>(1);
        kept[0] = draw;
        EndUpdateAndKeepState(number);
        var job = new AppDrawJob<TDraw>
        {
            FrameNumber = number,
            Draw = kept
        };
        Volatile.Write(ref _drawnFrameNumber, number);
        Jobs.ScheduleDraw(job, JobTypeName<TDraw>.Value);
        FullScreenSetting.KeepIfChanged();
        Profiler.End();
    }

    internal static void RunDraw<TDraw>(long number, in TDraw draw)
        where TDraw : unmanaged, IDrawJob
    {
        ref var frame = ref GetRecord(number);
        frame.DrawStartTicks = Stopwatch.GetTimestamp();
        draw.Draw(new DrawFrame(number));
        Jobs.WaitForTheDrawsJobs();
        frame.DrawJobsEndTicks = Stopwatch.GetTimestamp();
        Volatile.Write(ref _drawnFrameNumber, 0);
        Submit(ref frame);
        frame.DrawEndTicks = Stopwatch.GetTimestamp();
        ShowFrame(frame);
    }

    internal static void EndFrame(long number)
    {
        Profiler.Begin("App.EndFrame"u8);
        SubmitFrame(number);
        FullScreenSetting.KeepIfChanged();
        Profiler.End();
    }

    internal static bool KeepsPlayerData(
        bool hasWindow,
        bool isShownInStudio,
        bool isRecordingOrReplaying)
    {
        return (hasWindow || isShownInStudio) && !isRecordingOrReplaying;
    }

    private static bool IsBegun(long number)
    {
        return _isFrameBegun && number == _frameNumber;
    }

    private static ref AppFrameState GetRecord(long number)
    {
        return ref _frames[(int)(number % FramesInFlight)];
    }

    private static void MarkFrame()
    {
        if (_frameNumber == 0)
        {
            Profiler.MarkFrame(1);
            return;
        }

        var memoryIndex = GetRecord(_frameNumber).MemoryIndex;
        Profiler.MarkFrame(
            _frameNumber + 1,
            ref _frameMemories[memoryIndex].EventsStack,
            _keptFramesAllocator);
    }

    private static MemoryAllocator GetFrameAllocator(int memoryIndex)
    {
        return memoryIndex < FramesInFlight ? Memory.Allocator : _keptFramesAllocator;
    }

    private static int TakeFrameMemory(long frameNumber)
    {
        var index = 0;
        while (IsFrameMemoryUsed(_frameMemories[index].FrameNumber, frameNumber))
        {
            index++;
        }

        ref var memory = ref _frameMemories[index];
        memory.FrameNumber = frameNumber;
        if (memory.Stack.IsAlive)
        {
            memory.Stack.Clear();
        }

        if (memory.EventsStack.IsAlive)
        {
            memory.EventsStack.Clear();
        }

        return index;
    }

    private static bool IsFrameMemoryUsed(long usedNumber, long frameNumber)
    {
        return usedNumber > 0 && (usedNumber > frameNumber - FramesInFlight || Profiler.IsFrameKept(usedNumber));
    }

    private static bool TryBeginFrame(out AppFrame frame)
    {
        frame = default;
        if (!IsRunning)
        {
            Checks.Fail("A frame was begun while no game is running."u8);
            return false;
        }

        if (_isFrameBegun)
        {
            Checks.Fail("A frame was begun before the last one was ended, so the last one isn't shown."u8);
            AbandonFrame();
        }

        var frameNumber = _frameNumber + 1;
        ref var record = ref GetRecord(frameNumber);
        if (record.IsSubmitted)
        {
            Profiler.BeginStage(ProfilerStage.GpuWait);
            _finishedFrames.Wait((ulong)record.Number);
            Profiler.EndStage(ProfilerStage.GpuWait);
        }

        if (StudioView.IsAlive)
        {
            Jobs.WaitForDraw();
        }

        PumpBrowserEvents();
        _changes.BeginFrame(Display.ChangeCount);

        if (_hasWindow && (Display.IsQuitRequested || Display.Window.IsCloseRequested))
        {
            return false;
        }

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

        Profiler.BeginStage(ProfilerStage.ScreenWait);
        var swapchainFrame = _hasWindow && Display.Window.IsVisible ? AcquireSwapchainFrame() : default;
        if (_hasWindow && !swapchainFrame.IsAcquired)
        {
            WaitForHiddenFrame();
        }

        if (StudioView.IsAlive)
        {
            WaitForStudioFrame();
        }

        Profiler.EndStage(ProfilerStage.ScreenWait);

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

        GpuMemoryInfo.MeasureBudget(frameNumber);
        MemoryWarnings.LogNewlyOverBudget();
        record.CommandPool.Reset();
        record = new AppFrameState
        {
            Number = frameNumber,
            CommandPool = record.CommandPool,
            MemoryIndex = TakeFrameMemory(frameNumber),
            RenderTexture = record.RenderTexture,
            ElapsedTime = elapsedTime,
            Commands = record.CommandPool.Begin(Profiler.IsRecording),
            SwapchainFrame = swapchainFrame,
            RenderTarget = GetRenderTarget(swapchainFrame, record.RenderTexture),
            MinimumFrameTime = _pacing.MinimumFrameTime,
            IsStateChecked = _recording.IsAlive || _replay.IsAlive
        };
        _frameNumber = frameNumber;
        _isFrameBegun = true;
        PumpBrowserEvents();
        if (_hasWindow)
        {
            Input.ReadGamepads(Display.Window.IsFocused);
        }

        record.InputEvents = Input.TakeEvents(GetStack(ref record));
        Profiler.MarkInput();
        Profiler.BeginStage(ProfilerStage.Update);
        Jobs.EnterStage(FrameStage.Update);
        if (_recording.IsAlive)
        {
            var renderTarget = record.RenderTarget;
            var hasImage = renderTarget.IsAlive;
            _recording.WriteSize(hasImage ? renderTarget.Width : 0, hasImage ? renderTarget.Height : 0);
            _recording.WriteEvents(record.InputEvents.AsSpan());
            _recording.Flush();
        }

        record.InputEventCount = DevUi.TakeEvents(record.InputEvents.AsSpan());
        frame = new AppFrame(frameNumber);
        return true;
    }

    private static void PumpBrowserEvents()
    {
        if (_hasWindow && TargetPlatform.IsBrowser)
        {
            _ = Display.PumpEvents();
        }
    }

    private static void ReadGpuTimes()
    {
        if (!Profiler.IsEnabled || GpuTimes.AreAllTaken)
        {
            return;
        }

        var lastFinishedFrame = (ulong)LastFinishedFrame;
        while (GpuTimes.TryTake(lastFinishedFrame, out var time))
        {
            Profiler.AddGpuTime((long)time.CompletionValue, time.StartTicks, time.EndTicks);
        }
    }

    private static void SubmitFrame(long number)
    {
        if (!IsBegun(number))
        {
            Checks.Fail("A frame was ended twice, or before it was begun."u8);
            return;
        }

        EndUpdateAndKeepState(number);
        ref var frame = ref GetRecord(number);
        Submit(ref frame);
        Profiler.EndStage(ProfilerStage.Draw);
        ShowFrame(frame);
    }

    private static void EndUpdateAndKeepState(long number)
    {
        Jobs.EnterStage(FrameStage.None);
        Profiler.EndStage(ProfilerStage.Update);
        FinishLastDraw(number);
        _isFrameBegun = false;
        ref var frame = ref GetRecord(number);
        if (_recording.IsAlive && frame.IsStateHashed)
        {
            _recording.WriteState(frame.StateHash);
        }

        if (_replay.IsAlive)
        {
            CheckReplayState(frame);
        }

        if (_worldFile.IsAlive && IsLastFrame(number))
        {
            WriteWorlds(number);
        }
    }

    private static bool IsLastFrame(long number)
    {
        return number == _frameLimit || (_replay.IsAlive && (_isReplayFailed || number == _replay.FrameCount));
    }

    private static void WriteWorlds(long number)
    {
        var written = _worldFile.Write(number);
        if (written.IsError)
        {
            Log.Write(LogLevel.Error, "The worlds of frame {0} couldn't be written: {1}"u8, number, written.Error);
            _isWorldFileMissing = true;
        }

        _worldFile.Destroy();
    }

    private static void FinishLastDraw(long number)
    {
        Jobs.WaitForDraw();
        ref var last = ref GetRecord(number - 1);
        if (last.DrawEndTicks == 0)
        {
            return;
        }

        Profiler.SetStageTime(
            last.Number,
            ProfilerStage.Draw,
            last.DrawStartTicks,
            last.DrawEndTicks);
        Profiler.AddDrawJobTime(
            last.Number,
            last.DrawBudgetShare,
            last.DrawJobsEndTicks - last.DrawStartTicks);
        last.DrawEndTicks = 0;
    }

    private static void Submit(ref AppFrameState frame)
    {
        if (_replayView.IsAlive && frame.SwapchainFrame.IsAcquired)
        {
            _replayView.Draw(
                frame.Commands,
                frame.RenderTarget,
                frame.SwapchainFrame.RenderTarget);
        }

        frame.Commands.End();
        frame.IsSubmitted = true;
        if (frame.SwapchainFrame.IsAcquired)
        {
            Gpu.SubmitAndPresent(
                frame.Commands,
                frame.SwapchainFrame,
                _finishedFrames,
                (ulong)frame.Number,
                frame.MinimumFrameTime);
        }
        else
        {
            Gpu.Submit(frame.Commands, _finishedFrames, (ulong)frame.Number);
        }

        StudioView.Submit(frame.Number);
    }

    private static void ShowFrame(in AppFrameState frame)
    {
        if (_hasWindow)
        {
            Display.WakeToChange();
        }

        if (_frameImages.IsDue(frame.Number) && frame.RenderTarget.IsAlive)
        {
            WriteImage(frame);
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

    private static GpuTexture GetRenderTarget(GpuSwapchainFrame swapchainFrame, GpuTexture renderTexture)
    {
        if (renderTexture.IsAlive)
        {
            if (_replay.IsWithoutImage)
            {
                return default;
            }

            return StudioView.IsAlive ? StudioView.TakeTarget(renderTexture) : renderTexture;
        }

        return swapchainFrame.IsAcquired ? swapchainFrame.RenderTarget : default;
    }

    private static void RunThread<TApp>()
        where TApp : IApp
    {
        _exitCode = TApp.Run();
        if (_isFrameBegun)
        {
            AbandonFrame();
        }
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

        var appArguments = File.GetAppArguments(rawArguments[..rawArgumentsLength]);
        var commandLineRead = AppCommandLine.Read(appArguments, out var commandLine);
        if (commandLineRead.IsError)
        {
            return commandLineRead.Error;
        }

        var idSet = File.SetGameId(options.Id);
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
        File.IsSafeMode = commandLine.IsSafeMode;
        Log.IsReadByAProgram = commandLine.IsStartedByStudio;

        if (!commandLine.UnknownArgument.IsEmpty && !IsRunByTests)
        {
            return Error.Create(ErrorCode.NotParsed, "The command line's '{0}' isn't an option that DNA knows."u8, commandLine.UnknownArgument);
        }

        _areBudgetsHard = commandLine.AreBudgetsHard || options.Automation.AreBudgetsHard;
        if (_areBudgetsHard && !Profiler.IsEnabled)
        {
            return new Error(ErrorCode.NotSupported, "The budgets can't be hard, because the game is built without the profiler."u8);
        }

        if (_areBudgetsHard && options.FrameTimeBudget <= TimeSpan.Zero)
        {
            return new Error(ErrorCode.OutOfRange, "The budgets can't be hard, because the game's options have no FrameTimeBudget."u8);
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

            Multiplayer.Recording = _recording;
        }

        var worldFile = commandLine.WorldFile.IsEmpty ? options.Automation.WorldFile : commandLine.WorldFile;
        if (!worldFile.IsEmpty && frameCount == 0 && !_replay.IsAlive)
        {
            return new Error(ErrorCode.NotSupported, "A world file is written after the last frame, so it needs a number of frames to run or a recording to replay."u8);
        }

        if (!worldFile.IsEmpty)
        {
            WorldFile.Create(worldFile, out _worldFile);
        }

        result = Multiplayer.ChooseMatch(commandLine.Match);
        if (result.IsError)
        {
            return result.Error;
        }

        StudioConnection.Initialize(commandLine.IsStartedByStudio);
        SharedState.HasWindow = _hasWindow;
        SharedState.IsRecordingOrReplaying = _recording.IsAlive || _replay.IsAlive;
        SharedState.IsReplaying = _replay.IsAlive;
        Display.Settings.IsReplaying = _replay.IsAlive;
        Display.Settings.IsShownInStudio = commandLine.IsShownInStudio;
        File.IsPlayerDataKept = KeepsPlayerData(_hasWindow, commandLine.IsShownInStudio, IsRecordingOrReplaying);
        Multiplayer.IsRecordingOrReplaying = IsRecordingOrReplaying;
        if (_hasWindow && _replay.IsAlive)
        {
            Display.RefuseFullScreen();
        }

        result = CreateFrames(options.FrameMemoryGpuBytes);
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

            result = StudioView.Initialize(_finishedFrames);
            if (result.IsError)
            {
                return result.Error;
            }
        }

        result = CreateRenderTextures(
            StudioView.IsAlive ? StudioView.First.Width : options.Width,
            StudioView.IsAlive ? StudioView.First.Height : options.Height,
            options.SwapchainFormat);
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

        return FrameImages.Create(imageFolder, imageInterval, _frames[0].RenderTexture, out _frameImages);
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

        var last = _frames[0].RenderTexture;
        if (!last.IsAlive)
        {
            LogOtherSize(swapchainFrame);
            return Result.Success;
        }

        if (last.Width == _replay.Width && last.Height == _replay.Height)
        {
            return Result.Success;
        }

        Gpu.WaitIdle();
        return CreateRenderTextures(
            _replay.Width,
            _replay.Height,
            last.Format);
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

    private static Result CreateRenderTextures(
        int width,
        int height,
        GpuPixelFormat format)
    {
        foreach (ref var frame in _frames.AsSpan())
        {
            var renderTexture = Gpu.CreateRenderTexture(width, height, format);
            if (renderTexture.IsError)
            {
                return renderTexture.Error;
            }

            frame.RenderTexture.Destroy();
            frame.RenderTexture = renderTexture.Value;
        }

        return Result.Success;
    }

    private static Result CreateFrames(long frameMemoryGpuBytes)
    {
        var finishedFrames = Gpu.CreateTimeline();
        if (finishedFrames.IsError)
        {
            return finishedFrames.Error;
        }

        _finishedFrames = finishedFrames.Value;
        _frames = ArrayFrozen.Create<AppFrameState>(Memory.Allocator, FramesInFlight);
        if (!_frames.IsAlive || !CreateFrameMemories())
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the game's frames."u8);
        }

        foreach (ref var frame in _frames.AsSpan())
        {
            var commandPool = Gpu.CreateCommandPool(frameMemoryGpuBytes);
            if (commandPool.IsError)
            {
                return commandPool.Error;
            }

            frame.CommandPool = commandPool.Value;
        }

        return Result.Success;
    }

    private static bool CreateFrameMemories()
    {
        _frameMemories = ArrayFrozen.Create<AppFrameMemory>(Memory.Allocator, FrameMemoryCount);
        if (!Profiler.IsEnabled)
        {
            return _frameMemories.IsAlive;
        }

        _keptFramesBudget = MemoryBudget.Create("Kept frames"u8, long.MaxValue, isMeasured: false);
        _keptFramesAllocator = Memory.CreateAllocator(_keptFramesBudget, "Kept frames"u8);
        return _frameMemories.IsAlive && _keptFramesAllocator.IsAlive;
    }

    private static void DestroyFrameMemories()
    {
        if (_frameMemories.IsAlive)
        {
            foreach (ref var memory in _frameMemories.AsSpan())
            {
                memory.Stack.Destroy();
                memory.EventsStack.Destroy();
            }
        }

        _frameMemories.Destroy();
        _frameMemories = default;
        _keptFramesAllocator.Destroy();
        _keptFramesAllocator = default;
        if (_keptFramesBudget.IsAlive)
        {
            _keptFramesBudget.Destroy();
        }

        _keptFramesBudget = default;
    }

    private static GpuSwapchainFrame AcquireSwapchainFrame()
    {
        ref var settings = ref Display.Settings;
        settings.FrameRate = Display.ReadFrameRate();
        _pacing = FramePacing.Create(settings.FrameRateTarget, settings.FrameRate);
        Display.WaitForRefreshes(_pacing, _frameTimestamp);
        Display.Window.GetSizeInPixels(out var width, out var height);
        return Gpu.Acquire(width, height);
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
            StudioView.SendFinished();
            Thread.Sleep(1);
        }
    }

    private static void WriteImage(in AppFrameState frame)
    {
        _finishedFrames.Wait((ulong)frame.Number);
        var written = _frameImages.Write(frame.Number, frame.RenderTarget);
        if (written.IsError)
        {
            Log.Write(LogLevel.Error, "The game's images stop here, because frame {0}'s couldn't be written: {1}"u8, frame.Number, written.Error);
            _frameImages.Destroy();
        }
    }

    private static void CheckReplayState(in AppFrameState frame)
    {
        if (_isReplayFailed || !_replay.TryGetStateHash(frame.Number, out var recordedHash))
        {
            return;
        }

        if (!frame.IsStateHashed)
        {
            Log.Write(LogLevel.Error, "The replay stops at frame {0}, because the game added nothing to the frame's state hash, and the recording has one."u8, frame.Number);
            _isReplayFailed = true;
        }
        else if (frame.StateHash != recordedHash)
        {
            Log.Write(LogLevel.Error, "The replay stops at frame {0}, because the game's state differs from the recording's: its hash is {1:x16}, not {2:x16}."u8, frame.Number, frame.StateHash, recordedHash);
            _isReplayFailed = true;
        }
    }

    private static void StopRecording()
    {
        Multiplayer.Recording = default;
        if (!_recording.Destroy())
        {
            Log.Write(LogLevel.Error, "The input recording couldn't be written, so it stops here."u8);
        }
    }

    private static void AbandonFrame()
    {
        Jobs.EnterStage(FrameStage.None);
        Jobs.WaitForDraw();
        _isFrameBegun = false;
        ref var frame = ref GetRecord(_frameNumber);
        frame.Commands.Abandon();
        frame.SwapchainFrame.Release();
    }

    private static void DestroyFrames()
    {
        if (!_frames.IsAlive)
        {
            return;
        }

        if (Profiler.IsEnabled)
        {
            GpuTimes.Clear();
        }

        foreach (ref var frame in _frames.AsSpan())
        {
            frame.CommandPool.Destroy();
            frame.RenderTexture.Destroy();
        }

        DestroyFrameMemories();
        _frames.Destroy();
    }

    private static void Shutdown()
    {
        Gpu.WaitIdle();
        DestroyFrames();
        _replayView.Destroy();
        _frameImages.Destroy();
        _worldFile.Destroy();
        _replay.Destroy();
        Multiplayer.MatchReplay = default;
        StopRecording();
        SharedState.HasWindow = false;
        SharedState.IsRecordingOrReplaying = false;
        SharedState.IsReplaying = false;
        File.IsPlayerDataKept = false;
        File.IsSafeMode = false;
        Multiplayer.IsRecordingOrReplaying = false;
        Log.IsReadByAProgram = false;
        StudioConnection.Shutdown();
        StudioView.Shutdown();
        StopSignals.Shutdown();
        Modules.Shutdown();
        _frames = default;
        _finishedFrames = default;
        _frameNumber = 0;
        _drawnFrameNumber = 0;
        _frameTimestamp = 0;
        _firstFrameTimestamp = 0;
        _frameTime = default;
        _fixedFrameTime = default;
        _changes = default;
        _frameLimit = 0;
        _isReplayFailed = false;
        _isWorldFileMissing = false;
        _isOtherSizeLogged = false;
    }
}
