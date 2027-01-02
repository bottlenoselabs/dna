// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameConnectionFunctions
{
    public static ReadOnlySpan<byte> PauseRequest => "pause\n"u8;

    public static ReadOnlySpan<byte> ResumeRequest => "resume\n"u8;

    public static ReadOnlySpan<byte> StepRequest => "step\n"u8;

    private static ReadOnlySpan<byte> ClockRequest => "clock\n"u8;

    private static ReadOnlySpan<byte> ClockAnswer => "clock "u8;

    private static ReadOnlySpan<byte> PluginMissingAnswer => "plugin missing"u8;

    public static void Update(
        ref GameConnection connection,
        ref ChildProgram program,
        ref GameView view,
        in RunLog log)
    {
        var hotReload = default(HotReload);
        Update(
            ref connection,
            ref program,
            ref view,
            ref hotReload,
            log,
            DateTime.Now);
    }

    public static void Update(
        ref GameConnection connection,
        ref ChildProgram program,
        ref GameView view,
        ref HotReload hotReload,
        in RunLog log,
        DateTime now)
    {
        var metrics = default(GameMetrics);
        var snapshots = default(MemorySnapshotList);
        var entities = default(GameEntities);
        Update(
            ref connection,
            ref program,
            ref view,
            ref hotReload,
            ref metrics,
            ref snapshots,
            ref entities,
            log,
            now);
    }

    public static void Update(
        ref GameConnection connection,
        ref ChildProgram program,
        ref GameView view,
        ref HotReload hotReload,
        ref GameMetrics metrics,
        ref MemorySnapshotList snapshots,
        ref GameEntities entities,
        in RunLog log,
        DateTime now)
    {
        ReadAnswers(
            ref connection,
            ref program,
            ref view,
            ref hotReload,
            ref metrics,
            ref snapshots,
            ref entities,
            log,
            now);
        if (!connection.IsWaiting)
        {
            connection.IsWaiting = !program.WriteInput(ClockRequest).IsError;
        }
    }

    public static bool TryReadAnswer(ref GameConnection connection, StringSpan line)
    {
        var rest = line.AsUtf8();
        if (rest.SequenceEqual(PluginMissingAnswer))
        {
            connection.IsPluginMissing = true;
            return true;
        }

        if (!rest.StartsWith(ClockAnswer))
        {
            return false;
        }

        rest = rest[ClockAnswer.Length..];
        var state = ReadState(TakeWord(ref rest));
        var isStepCountRead = TryReadNumber(TakeWord(ref rest), out var stepCount);
        var isTimeRead = TryReadNumber(TakeWord(ref rest), out var milliseconds);
        if (state == GameClockState.None || !isStepCountRead || !isTimeRead || !rest.IsEmpty)
        {
            return false;
        }

        connection.State = state;
        connection.StepCount = stepCount;
        connection.Time = TimeSpan.FromMilliseconds(milliseconds);
        connection.IsWaiting = false;
        return true;
    }

    internal static bool TryReadFrame(ref GameView view, StringSpan line)
    {
        var rest = line.AsUtf8();
        var isFrame = TakeWord(ref rest).SequenceEqual("frame"u8);
        var isNumberRead = TryReadNumber(TakeWord(ref rest), out var index);
        if (!isFrame || !isNumberRead || !rest.IsEmpty || !view.IsAlive || index >= GpuSharedTextures.Count)
        {
            return false;
        }

        view.Receive((int)index);
        return true;
    }

    internal static bool TryReadTyping(ref GameView view, StringSpan line)
    {
        var isTyping = line == "typing 1"u8;
        if (!view.IsAlive || (!isTyping && line != "typing 0"u8))
        {
            return false;
        }

        view.Control.IsTyping = isTyping;
        return true;
    }

    private static void ReadAnswers(
        ref GameConnection connection,
        ref ChildProgram program,
        ref GameView view,
        ref HotReload hotReload,
        ref GameMetrics metrics,
        ref MemorySnapshotList snapshots,
        ref GameEntities entities,
        in RunLog log,
        DateTime now)
    {
        int length;
        do
        {
            length = program.ReadOutput(connection.Lines.GetFree(), out _);
            connection.Lines.Advance(length);
            while (connection.Lines.TryTakeLine(out var line))
            {
                if (!line.IsEmpty
                    && !TryReadFrame(ref view, line)
                    && !TryReadTyping(ref view, line)
                    && !(metrics.IsAlive && GameMetricsFunctions.TryReadLine(ref metrics, line))
                    && !(snapshots.IsAlive && MemorySnapshotListFunctions.TryReadLine(ref snapshots, line))
                    && !(entities.IsAlive && GameEntitiesFunctions.TryReadLine(ref entities, line))
                    && !(hotReload.IsAlive && HotReloadFunctions.TryReadReload(ref hotReload, line, now))
                    && !TryReadAnswer(ref connection, line))
                {
                    RunLogFunctions.AddOutput(log, line);
                }
            }
        }
        while (length > 0);
    }

    private static GameClockState ReadState(ReadOnlySpan<byte> word)
    {
        if (word.SequenceEqual("playing"u8))
        {
            return GameClockState.Playing;
        }

        if (word.SequenceEqual("paused"u8))
        {
            return GameClockState.Paused;
        }

        if (word.SequenceEqual("recording"u8))
        {
            return GameClockState.Recording;
        }

        return word.SequenceEqual("replaying"u8) ? GameClockState.Replaying : GameClockState.None;
    }

    private static ReadOnlySpan<byte> TakeWord(scoped ref ReadOnlySpan<byte> rest)
    {
        var length = rest.IndexOf((byte)' ');
        var word = length < 0 ? rest : rest[..length];
        rest = length < 0 ? default : rest[(length + 1)..];
        return word;
    }

    private static bool TryReadNumber(ReadOnlySpan<byte> word, out long number)
    {
        return Utf8.ReadInteger(word, out number) == word.Length && !word.IsEmpty && number >= 0;
    }
}
