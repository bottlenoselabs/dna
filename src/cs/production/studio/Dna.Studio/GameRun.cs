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
    public StringBounded Result;
    public ChildProgram Program;
    public GameRunStep Step;
    public int ChosenGame;
    public bool HasWindow;
    public bool IsStopping;

    public readonly bool IsAlive => Project.IsAlive && ProgramPath.IsAlive && Result.IsAlive;

    public readonly bool IsRunning => Step != GameRunStep.None;

    private static ReadOnlySpan<byte> GamesPath => "Games.txt"u8;

    private static ReadOnlySpan<byte> BuildAssetyardCommandPath => "BuildAssetyard.txt"u8;

    private static ReadOnlySpan<byte> CookCommandPath => "CookGame.txt"u8;

    private static ReadOnlySpan<byte> BuildCommandPath => "BuildGame.txt"u8;

    public static GameRun Create()
    {
        return new GameRun
        {
            Games = Read(GamesPath),
            BuildAssetyardCommand = Read(BuildAssetyardCommandPath),
            CookCommand = Read(CookCommandPath),
            BuildCommand = Read(BuildCommandPath),
            Project = StringBounded.Create(Memory.Allocator, MaximumPathBytes),
            ProgramPath = StringBounded.Create(Memory.Allocator, MaximumPathBytes),
            Result = StringBounded.Create(Memory.Allocator, MaximumProblemBytes)
        };
    }

    public void Destroy()
    {
        Program.Stop();
        Program.Destroy();
        Result.Destroy();
        ProgramPath.Destroy();
        Project.Destroy();
        Memory.Allocator.Free(BuildCommand);
        Memory.Allocator.Free(CookCommand);
        Memory.Allocator.Free(BuildAssetyardCommand);
        Memory.Allocator.Free(Games);
        this = default;
    }

    private static MemoryBlock Read(ReadOnlySpan<byte> path)
    {
        var file = Files.Open(FileFolder.Game, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            Log.Error("{0} couldn't be read, so DNA Studio can't start games: {1}"u8, path, read.Error);
        }

        return block;
    }
}
