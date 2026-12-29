// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameRunFunctions
{
    private const int ReadBytes = 256;

    private static ReadOnlySpan<byte> LineEnd => "\n"u8;

    private static ReadOnlySpan<byte> WithoutWindowOptions => "\n--no-window\n--frame-count\n600\n--frame-time\n0.0166667"u8;

    public static void Start(
        ref GameRun run,
        ReadOnlySpan<byte> project,
        bool hasWindow)
    {
        if (run.IsRunning)
        {
            return;
        }

        run.Result.Clear();
        if (Game.IsReplaying)
        {
            _ = run.Result.Append("A replay doesn't start games."u8);
            return;
        }

        run.Project.Clear();
        _ = run.Project.Append(project);
        run.ProgramPath.Clear();
        run.HasWindow = hasWindow;
        StartStep(ref run, GameRunStep.BuildingAssetyard);
    }

    public static void Update(ref GameRun run)
    {
        if (!run.IsRunning)
        {
            return;
        }

        var hasEnded = run.Program.HasEnded(out var exitCode);
        if (!TryReadProgramPath(ref run) || !hasEnded)
        {
            return;
        }

        run.Program.Destroy();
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

    private static void StartStep(ref GameRun run, GameRunStep step)
    {
        var commandBytes = run.BuildAssetyardCommand.Length + run.CookCommand.Length + run.BuildCommand.Length;
        var pathBytes = run.Project.Length + run.ProgramPath.Length;
        var arguments = Memory.LocalStack.CreateStringBounded(commandBytes + pathBytes + LineEnd.Length + WithoutWindowOptions.Length);
        WriteArguments(run, step, arguments);
        var options = new ChildProgramOptions { IsOutputRead = step == GameRunStep.Building };
        var started = ChildProgram.Create(arguments.AsUtf8(), options);
        arguments.Destroy();
        if (started.IsError)
        {
            run.Step = GameRunStep.None;
            _ = run.Result.Append(started.Error);
            return;
        }

        run.Program = started.Value;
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
                _ = arguments.Append(GameListFunctions.GetFolder(run.Project.AsUtf8()));
                break;
            case GameRunStep.Building:
                _ = arguments.Append(run.BuildCommand.Bytes);
                _ = arguments.Append(LineEnd);
                _ = arguments.Append(run.Project.AsUtf8());
                break;
            default:
                _ = arguments.Append(run.ProgramPath.AsUtf8());
                _ = arguments.Append(run.HasWindow ? default : WithoutWindowOptions);
                break;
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
        var name = GameListFunctions.GetName(run.Project.AsUtf8());
        if (run.IsStopping)
        {
            _ = run.Result.AppendFormat("{0} was stopped."u8, name);
        }
        else if (run.Step == GameRunStep.BuildingAssetyard)
        {
            _ = run.Result.Append("Assetyard, which cooks a game's assets, couldn't be built. The errors are in DNA Studio's terminal."u8);
        }
        else if (run.Step == GameRunStep.Cooking)
        {
            _ = run.Result.AppendFormat("{0}'s assets couldn't be cooked. The errors are in DNA Studio's terminal."u8, name);
        }
        else if (run.Step == GameRunStep.Building)
        {
            _ = run.Result.AppendFormat("{0} couldn't be built. The errors are in DNA Studio's terminal."u8, name);
        }
        else if (exitCode != 0)
        {
            _ = run.Result.AppendFormat("{0} ended with the exit code {1}. Its messages are in DNA Studio's terminal."u8, name, exitCode);
        }
        else if (!run.HasWindow)
        {
            _ = run.Result.AppendFormat("{0} played 600 frames without a window, and ended without an error."u8, name);
        }

        run.IsStopping = false;
        run.Step = GameRunStep.None;
    }
}
