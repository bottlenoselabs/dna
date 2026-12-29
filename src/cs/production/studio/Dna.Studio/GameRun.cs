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
    public GameRunStep Step;
    public GameRunKind Kind;
    public int ChosenGame;
    public bool IsStopping;

    public readonly bool IsAlive => Project.IsAlive && ProgramPath.IsAlive && RecordingPath.IsAlive && Result.IsAlive;

    public readonly bool IsRunning => Step != GameRunStep.None;

    public readonly bool CanPause => !IsStopping && Connection.CanPause;

    public readonly bool IsUsingAssetyard => Step is GameRunStep.BuildingAssetyard or GameRunStep.Cooking;

    public readonly ReadOnlySpan<byte> ChosenProject => GameListFunctions.GetProject(Games.Bytes, ChosenGame);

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
            Result = StringBounded.Create(Memory.Allocator, MaximumProblemBytes)
        };
    }

    public void Destroy()
    {
        Program.Stop();
        Program.Destroy();
        Connection.Destroy();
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
