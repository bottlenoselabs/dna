// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class StudioConnection
{
    public const int MaximumEventBytes = InputText.MaximumLineLength;

    internal const int SnapshotLineCapacity = ProgramPipe.MaximumWriteBytes;

    private const int RequestCapacity = 1024;
    private const int ClockRequestCapacity = 512;
    private const int AnswerCapacity = 128;

    private static LineBuffer _requests;
    private static LineBuffer _clockRequests;
    private static Plugin _plugin;
    private static bool _isAnswerDue;
    private static bool _isPausedByStudio;
    private static bool _isTypingTold;
    private static bool _hasEnded;

    private static StringSpan PluginName => "Dna.Studio.Plugin"u8;

    private static StringSpan ReloadPrefix => "\nreload "u8;

    private static StringSpan SnapshotPrefix => "\nsnapshot "u8;

    public static void WriteEvent(in InputEvent inputEvent, StringBounded request)
    {
        Span<byte> line = stackalloc byte[MaximumEventBytes];
        var mousePosition = InputText.UnknownMousePosition;
        var length = InputText.WriteEvent(
            1,
            inputEvent,
            ref mousePosition,
            line);
        _ = request.Append(line[..length]);
    }

    public static Result Write(ReadOnlySpan<byte> bytes)
    {
        return DevUi.IsStartedByStudio ? ParentProgram.WriteOutput(bytes) : new Error(ErrorCode.Destroyed, "DNA Studio isn't connected."u8);
    }

    [EndsRef]
    internal static void Update(ref StepClock clock)
    {
        if (!_requests.IsAlive)
        {
            return;
        }

        while (_clockRequests.TryTakeLine(out var request))
        {
            _isAnswerDue |= TryObey(request, ref clock);
        }

        _ = StudioSelection.ClearIfGone();
        StudioView.SendFinished();
        if (_isAnswerDue)
        {
            var answer = Memory.LocalStack.CreateStringBounded(AnswerCapacity);
            WriteAnswer(answer, clock);
            _isAnswerDue = ParentProgram.WriteOutput(answer.AsUtf8()).IsError;
            answer.Destroy();
        }

        if (_hasEnded)
        {
            clock.IsPaused &= !_isPausedByStudio;
            Shutdown();
        }
    }

    internal static void Initialize(bool isStartedByStudio)
    {
        if (!isStartedByStudio)
        {
            return;
        }

        _requests = LineBuffer.Create(RequestCapacity);
        _clockRequests = LineBuffer.Create(ClockRequestCapacity);
        DevUi.IsStartedByStudio = true;
        LoadPlugin();
    }

    internal static void ReadRequests()
    {
        if (!_requests.IsAlive)
        {
            return;
        }

        int length;
        do
        {
            length = ParentProgram.ReadInput(_requests.GetFree(), out _hasEnded);
            _requests.Advance(length);
            while (_requests.TryTakeLine(out var request))
            {
                if (!TryObeyNow(request))
                {
                    KeepForClock(request);
                }
            }
        }
        while (length > 0);

        TellIfTyping();
        TellReloads();
        TellSnapshot();
        if (_hasEnded)
        {
            StudioView.Abandon();
        }
    }

    internal static void Shutdown()
    {
        _plugin.Destroy();
        if (_requests.IsAlive)
        {
            DevUi.IsStartedByStudio = false;
            StudioSelection.Clear();
        }

        _requests.Destroy();
        _clockRequests.Destroy();
        _isAnswerDue = false;
        _isPausedByStudio = false;
        _isTypingTold = false;
        _hasEnded = false;
    }

    internal static bool TryObeyNow(StringSpan request)
    {
        if (request == "release"u8)
        {
            Input.ReleaseAll();
            return true;
        }

        if (request.AsUtf8().StartsWith("free "u8))
        {
            StudioView.GiveBack(request.AsUtf8()["free "u8.Length..]);
            return true;
        }

        if (request.AsUtf8().StartsWith("click "u8))
        {
            StudioSelection.ReadClick(request.AsUtf8()["click "u8.Length..]);
            return true;
        }

        var mousePosition = Vector2.Zero;
        var line = InputText.ReadLine(
            request.AsUtf8(),
            ref mousePosition,
            out _,
            out _,
            out _,
            out var inputEvent);
        if (line != InputTextLine.Event)
        {
            return false;
        }

        Input.SetMousePosition(mousePosition);
        Input.PushEvent(inputEvent);
        return true;
    }

    internal static bool TryObey(StringSpan request, ref StepClock clock)
    {
        var isPause = request == "pause"u8;
        var isResume = request == "resume"u8;
        var isStep = request == "step"u8;
        if (!isPause && !isResume && !isStep)
        {
            if (request == "clock"u8)
            {
                return true;
            }

            if (request == "show"u8)
            {
                if (clock.IsPaused && !Multiplayer.IsRecordingOrReplaying && !Multiplayer.IsClient)
                {
                    StudioSelection.AskToShow();
                }

                return false;
            }

            if (_plugin.IsAlive)
            {
                _ = _plugin.Command(request);
            }
            else
            {
                _ = Write("\nplugin missing\n"u8);
            }

            return false;
        }

        if (Multiplayer.IsRecordingOrReplaying || Multiplayer.IsClient)
        {
            return true;
        }

        _isPausedByStudio = !isResume;
        clock.IsPaused = _isPausedByStudio;
        if (isStep)
        {
            clock.StepOnce();
        }

        return true;
    }

    internal static void WriteAnswer(StringBounded answer, in StepClock clock)
    {
        _ = answer.AppendFormat(
            "\nclock {0} {1} {2}\n"u8,
            GetClockState(clock),
            clock.StepCount,
            (long)clock.Time.TotalMilliseconds);
    }

    internal static bool TryWriteSnapshot(StringBounded line, StringSpan playerDataPath)
    {
        Span<byte> path = stackalloc byte[File.MaximumPathLength];
        var length = File.WritePlayerDataPath(playerDataPath, path, out _);
        if (length < 0 || SnapshotPrefix.Length + length >= SnapshotLineCapacity)
        {
            Log.Warning("DNA Studio can't list the memory snapshot '{0}', because its path is too long."u8, playerDataPath);
            return false;
        }

        _ = line.Append(SnapshotPrefix);
        _ = line.Append(path[..length]);
        return line.Append("\n"u8);
    }

    private static void LoadPlugin()
    {
        if (TargetPlatform.IsBrowser)
        {
            return;
        }

        var loaded = Plugin.Load(PluginName);
        if (!loaded.IsError)
        {
            _plugin = loaded.Value;
        }
        else if (loaded.Error.Code != ErrorCode.FileMissing)
        {
            Log.Warning("DNA Studio's plugin couldn't be loaded: {0}"u8, loaded.Error);
        }
    }

    private static void KeepForClock(StringSpan request)
    {
        var free = _clockRequests.GetFree();
        if (request.Length >= free.Length)
        {
            return;
        }

        request.AsUtf8().CopyTo(free);
        free[request.Length] = (byte)'\n';
        _clockRequests.Advance(request.Length + 1);
    }

    private static void TellIfTyping()
    {
        var isTyping = Input.IsTextWanted;
        if (!StudioView.IsAlive || isTyping == _isTypingTold)
        {
            return;
        }

        if (!ParentProgram.WriteOutput(isTyping ? "\ntyping 1\n"u8 : "\ntyping 0\n"u8).IsError)
        {
            _isTypingTold = isTyping;
        }
    }

    private static void TellReloads()
    {
        while (HotReload.PollEvent(out var reloadEvent))
        {
            if (reloadEvent.Type != HotReloadEventType.AssetReloaded)
            {
                continue;
            }

            var line = Memory.LocalStack.CreateStringBounded(ReloadPrefix.Length + reloadEvent.Path.Length + 1);
            _ = line.Append(ReloadPrefix);
            _ = line.Append(reloadEvent.Path);
            _ = line.Append("\n"u8);
            _ = ParentProgram.WriteOutput(line.AsUtf8());
            line.Destroy();
        }
    }

    private static void TellSnapshot()
    {
        var path = Memory.LocalStack.CreateStringBounded(File.MaximumPathLength);
        if (DevUi.TryGetUntoldSnapshot(path))
        {
            var line = Memory.LocalStack.CreateStringBounded(SnapshotLineCapacity);
            if (!TryWriteSnapshot(line, path) || !ParentProgram.WriteOutput(line.AsUtf8()).IsError)
            {
                DevUi.SetSnapshotTold();
            }

            line.Destroy();
        }

        path.Destroy();
    }

    private static StringSpan GetClockState(in StepClock clock)
    {
        if (Display.Settings.IsReplaying)
        {
            return "replaying"u8;
        }

        if (Multiplayer.IsRecordingOrReplaying)
        {
            return "recording"u8;
        }

        return clock.IsPaused ? "paused"u8 : "playing"u8;
    }
}
