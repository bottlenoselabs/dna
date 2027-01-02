// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameRun
{
    private const int MaximumPathBytes = 4 * 1024;
    private const int MaximumProblemBytes = 1024;

    public MemoryBlock Games;
    public MemoryBlock BuildAssetyardCommand;
    public MemoryBlock CookCommand;
    public MemoryBlock BuildCommand;
    public StringBounded Project;
    public StringBounded ProgramPath;
    public StringBounded RecordingPath;
    public StringBounded Result;
    public ChildProgram Program;
    public GameConnection Connection;
    public GameView View;
    public Vector2 ViewPixels;
    public RunLog Log;
    public Diagnostics Diagnostics;
    public HotReload HotReload;
    public GameMetrics Metrics;
    public MemorySnapshotList Snapshots;
    public GameEntities Entities;
    public GameRunStep Step;
    public GameRunKind Kind;
    public int ChosenGame;
    public bool IsStopping;
    public bool IsShownInStudio;

    public readonly bool IsAlive => Project.IsAlive && ProgramPath.IsAlive && RecordingPath.IsAlive && Result.IsAlive && Log.Lines.IsAlive && Diagnostics.IsAlive && HotReload.IsAlive && Metrics.IsAlive && Snapshots.IsAlive && Entities.IsAlive;

    public readonly bool IsRunning => Step != GameRunStep.None;

    public readonly bool CanPause => !IsStopping && Connection.CanPause;

    public readonly bool IsPaused => CanPause && Connection.State == GameClockState.Paused;

    public readonly bool IsUsingAssetyard => Step is GameRunStep.BuildingAssetyard or GameRunStep.Cooking || HotReload.IsUsingAssetyard;

    public readonly StringSpan ChosenProject => GameListFunctions.GetProject(Games.Bytes, ChosenGame);

    public static GameRun Create()
    {
        return new GameRun
        {
            Games = BuildFiles.Read(BuildFiles.Games),
            BuildAssetyardCommand = BuildFiles.Read(BuildFiles.BuildAssetyardCommand),
            CookCommand = BuildFiles.Read(BuildFiles.CookCommand),
            BuildCommand = BuildFiles.Read(BuildFiles.BuildCommand),
            Project = StringBounded.Create(Memory.Allocator, MaximumPathBytes),
            ProgramPath = StringBounded.Create(Memory.Allocator, MaximumPathBytes),
            RecordingPath = StringBounded.Create(Memory.Allocator, MaximumPathBytes),
            Result = StringBounded.Create(Memory.Allocator, MaximumProblemBytes),
            Log = RunLog.Create(),
            Diagnostics = Diagnostics.Create(),
            HotReload = HotReload.Create(),
            Metrics = GameMetrics.Create(),
            Snapshots = MemorySnapshotList.Create(),
            Entities = GameEntities.Create(),
            IsShownInStudio = GpuSharedTextures.IsSupported
        };
    }

    public void Destroy()
    {
        Program.Stop();
        Program.Destroy();
        Connection.Destroy();
        View.Destroy();
        RunLogFunctions.Read(
            ref Log,
            ref Diagnostics,
            default);
        HotReload.Destroy();
        Snapshots.Destroy();
        Metrics.Destroy();
        Entities.Destroy();
        Diagnostics.Destroy();
        Log.Destroy();
        Result.Destroy();
        RecordingPath.Destroy();
        ProgramPath.Destroy();
        Project.Destroy();
        Memory.Allocator.Free(BuildCommand);
        Memory.Allocator.Free(CookCommand);
        Memory.Allocator.Free(BuildAssetyardCommand);
        Memory.Allocator.Free(Games);
        this = default;
    }
}
