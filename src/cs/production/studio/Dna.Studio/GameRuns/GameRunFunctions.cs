// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameRunFunctions
{
    private const int ReadBytes = 256;

    private static StringSpan LineEnd => "\n"u8;

    private static StringSpan WithoutWindowOptions => "\n--no-window\n--frame-count\n600\n--frame-time\n0.0166667"u8;

    private static StringSpan StudioOption => "\n--studio"u8;

    private static StringSpan ViewOption => "\n--studio-view"u8;

    private static StringSpan RecordOption => "\n--record-input\n"u8;

    private static StringSpan ReplayOption => "\n--replay-input\n"u8;

    public static void Start(
        ref GameRun run,
        StringSpan project,
        bool hasWindow)
    {
        if (CanStart(ref run))
        {
            Start(
                ref run,
                project,
                hasWindow ? GameRunKind.Playing : GameRunKind.PlayingWithoutWindow);
        }
    }

    public static void Record(ref GameRun run, StringSpan project)
    {
        if (!CanStart(ref run))
        {
            return;
        }

        run.RecordingPath.Clear();
        RecordingFiles.AppendFolder(run.RecordingPath, project);
        var created = File.CreateFolder(FileFolder.System, run.RecordingPath);
        if (created.IsError)
        {
            _ = run.Result.Append(created.Error);
            return;
        }

        _ = run.RecordingPath.AppendFormat("/{0:yyyy-MM-dd_HH-mm-ss}.recording"u8, DateTime.Now);
        Start(
            ref run,
            project,
            GameRunKind.Recording);
    }

    public static void Replay(
        ref GameRun run,
        StringSpan project,
        StringSpan recording)
    {
        if (!CanStart(ref run))
        {
            return;
        }

        run.RecordingPath.Clear();
        RecordingFiles.AppendPath(
            run.RecordingPath,
            project,
            recording);
        Start(
            ref run,
            project,
            GameRunKind.Replaying);
    }

    public static void Update(ref GameRun run)
    {
        Update(ref run, true);
    }

    public static void Update(ref GameRun run, bool isAssetyardFree)
    {
        var now = DateTime.Now;
        HotReloadFunctions.Update(
            ref run.HotReload,
            run,
            ref run.Diagnostics,
            isAssetyardFree,
            now);
        if (!run.IsRunning)
        {
            return;
        }

        var hasEnded = run.Program.HasEnded(out var exitCode);
        if (run.Connection.IsAlive)
        {
            GameConnectionFunctions.Update(
                ref run.Connection,
                ref run.Program,
                ref run.View,
                ref run.HotReload,
                ref run.Metrics,
                ref run.Snapshots,
                ref run.Entities,
                run.Log,
                now);
            run.View.ShowNewest(run.Program);
        }

        var gameFolder = GameListFunctions.GetFolder(run.Project);
        RunLogFunctions.Read(
            ref run.Log,
            ref run.Diagnostics,
            gameFolder);

        if (!TryReadProgramPath(ref run) || !hasEnded)
        {
            return;
        }

        RunLogFunctions.ReadLastLine(
            ref run.Log,
            ref run.Diagnostics,
            gameFolder);
        run.Program.Destroy();
        run.Connection.Destroy();
        run.View.Destroy();
        if (run.IsStopping || exitCode != 0 || run.Step == GameRunStep.Playing)
        {
            End(ref run, exitCode);
            return;
        }

        StartStep(ref run, run.Step + 1);
    }

    public static void Stop(ref GameRun run)
    {
        if (!run.IsRunning)
        {
            return;
        }

        run.Program.Stop();
        run.IsStopping = true;
    }

    public static void Ask(in GameRun run, ReadOnlySpan<byte> request)
    {
        if (run.CanPause)
        {
            _ = run.Program.WriteInput(request);
        }
    }

    private static bool CanStart(ref GameRun run)
    {
        if (run.IsRunning)
        {
            return false;
        }

        run.Result.Clear();
        if (App.IsReplaying)
        {
            _ = run.Result.Append("A replay doesn't start games."u8);
            return false;
        }

        return true;
    }

    private static void Start(
        ref GameRun run,
        StringSpan project,
        GameRunKind kind)
    {
        run.Project.Clear();
        _ = run.Project.Append(project);
        run.ProgramPath.Clear();
        run.Kind = kind;
        GameMetricsFunctions.Reset(ref run.Metrics);
        MemorySnapshotListFunctions.StartRun(ref run.Snapshots);
        GameEntitiesFunctions.Reset(ref run.Entities);
        RunLogFunctions.Start(ref run.Log, ref run.Diagnostics);
        StartStep(ref run, GameRunStep.BuildingAssetyard);
    }

    private static void StartStep(ref GameRun run, GameRunStep step)
    {
        var commandBytes = run.BuildAssetyardCommand.Length + run.CookCommand.Length + run.BuildCommand.Length;
        var pathBytes = run.Project.Length + run.ProgramPath.Length + run.RecordingPath.Length;
        var optionBytes = WithoutWindowOptions.Length + StudioOption.Length + ViewOption.Length + RecordOption.Length + ReplayOption.Length;
        var arguments = Memory.LocalStack.CreateStringBounded(commandBytes + pathBytes + LineEnd.Length + optionBytes);
        if (step == GameRunStep.Playing && run.Kind == GameRunKind.Playing && run.IsShownInStudio)
        {
            LendView(ref run);
        }

        WriteArguments(run, step, arguments);
        var isConnected = step == GameRunStep.Playing && run.Kind != GameRunKind.PlayingWithoutWindow;
        var options = new ChildProgramOptions
        {
            IsOutputRead = isConnected || step == GameRunStep.Building,
            ErrorFile = run.Log.Writer
        };
        var started = ChildProgram.Create(arguments, options);
        GpuSharedTextures.StopLending();
        arguments.Destroy();
        if (started.IsError)
        {
            run.Step = GameRunStep.None;
            run.View.Destroy();
            _ = run.Result.Append(started.Error);
            return;
        }

        run.Program = started.Value;
        run.Connection = isConnected ? GameConnection.Create() : default;
        run.Step = step;
    }

    private static void WriteArguments(
        in GameRun run,
        GameRunStep step,
        StringBounded arguments)
    {
        switch (step)
        {
            case GameRunStep.BuildingAssetyard:
                _ = arguments.Append(run.BuildAssetyardCommand.Bytes);
                break;
            case GameRunStep.Cooking:
                _ = arguments.Append(run.CookCommand.Bytes);
                _ = arguments.Append(LineEnd);
                _ = arguments.Append(GameListFunctions.GetFolder(run.Project));
                break;
            case GameRunStep.Building:
                _ = arguments.Append(run.BuildCommand.Bytes);
                _ = arguments.Append(LineEnd);
                _ = arguments.Append(run.Project);
                break;
            default:
                _ = arguments.Append(run.ProgramPath);
                WritePlayOptions(run, arguments);
                break;
        }
    }

    private static void WritePlayOptions(in GameRun run, StringBounded arguments)
    {
        _ = arguments.Append(StudioOption);
        switch (run.Kind)
        {
            case GameRunKind.PlayingWithoutWindow:
                _ = arguments.Append(WithoutWindowOptions);
                break;
            case GameRunKind.Recording:
                _ = arguments.Append(RecordOption);
                _ = arguments.Append(run.RecordingPath);
                break;
            case GameRunKind.Replaying:
                _ = arguments.Append(ReplayOption);
                _ = arguments.Append(run.RecordingPath);
                break;
            default:
                if (run.View.IsAlive)
                {
                    _ = arguments.Append(ViewOption);
                }

                break;
        }
    }

    private static void LendView(ref GameRun run)
    {
        var created = GpuSharedTextures.Create(
            (int)run.ViewPixels.X,
            (int)run.ViewPixels.Y,
            out run.View.Textures);
        if (created.IsError)
        {
            Log.Warning("The game opens in a window of its own, because DNA Studio can't show it: {0}"u8, created.Error);
        }
        else if (!run.View.Textures.LendToNextProgram())
        {
            Log.Warning("The game opens in a window of its own, because macOS couldn't pass DNA Studio's textures to it."u8);
            run.View.Destroy();
        }
    }

    private static bool TryReadProgramPath(ref GameRun run)
    {
        if (run.Step != GameRunStep.Building)
        {
            return true;
        }

        Span<byte> received = stackalloc byte[ReadBytes];
        var length = run.Program.ReadOutput(received, out var hasOutputEnded);
        while (length > 0)
        {
            _ = run.ProgramPath.Append(received[..length]);
            length = run.Program.ReadOutput(received, out hasOutputEnded);
        }

        return hasOutputEnded;
    }

    private static void End(ref GameRun run, int exitCode)
    {
        var name = GameListFunctions.GetName(run.Project);
        if (run.IsStopping)
        {
            _ = run.Result.AppendFormat("{0} was stopped."u8, name);
        }
        else if (run.Step == GameRunStep.BuildingAssetyard)
        {
            _ = run.Result.Append("Assetyard, which cooks a game's assets, couldn't be built. The errors are in Diagnostics."u8);
        }
        else if (run.Step == GameRunStep.Cooking)
        {
            _ = run.Result.AppendFormat("{0}'s assets couldn't be cooked. The errors are in Diagnostics."u8, name);
        }
        else if (run.Step == GameRunStep.Building)
        {
            _ = run.Result.AppendFormat("{0} couldn't be built. The errors are in Diagnostics."u8, name);
        }
        else if (exitCode != 0 && run.Kind == GameRunKind.Replaying)
        {
            _ = run.Result.AppendFormat("The replay of {0} stopped early, with the exit code {1}. Diagnostics says why."u8, name, exitCode);
        }
        else if (exitCode != 0)
        {
            _ = run.Result.AppendFormat("{0} ended with the exit code {1}. Its messages are in Diagnostics."u8, name, exitCode);
        }
        else if (run.Kind == GameRunKind.Recording)
        {
            _ = run.Result.AppendFormat("{0} was recorded as {1}."u8, name, RecordingFiles.GetName(run.RecordingPath));
        }
        else if (run.Kind == GameRunKind.Replaying)
        {
            _ = run.Result.AppendFormat("{0} replayed {1}, and ended without an error."u8, name, RecordingFiles.GetName(run.RecordingPath));
        }
        else if (run.Kind == GameRunKind.PlayingWithoutWindow)
        {
            _ = run.Result.AppendFormat("{0} played 600 frames without a window, and ended without an error."u8, name);
        }

        run.IsStopping = false;
        run.Step = GameRunStep.None;
    }
}
