// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct SoundDraft
{
    private const int MaximumRecipeBytes = 16 * 1024;
    private const int MaximumNameBytes = 64;
    private const int MaximumProblemBytes = 4 * 1024;

    public MemoryBlock BuildAssetyardCommand;
    public MemoryBlock CookCommand;
    public MemoryBlock StudioFolder;
    public StringBounded Description;
    public StringBounded Name;
    public StringBounded Question;
    public StringBounded Answer;
    public StringBounded Prompt;
    public StringBounded Recipe;
    public StringBounded Model;
    public StringBounded Result;
    public AnswerReader Reader;
    public ChildProgram Program;
    public SoundStep Step;
    public bool IsStopping;
    public bool IsCooked;
    public bool IsNew;

    public readonly bool IsAlive =>
        Description.IsAlive
        && Name.IsAlive
        && Question.IsAlive
        && Answer.IsAlive
        && Prompt.IsAlive
        && Recipe.IsAlive
        && Model.IsAlive
        && Result.IsAlive
        && Reader.IsAlive;

    public readonly bool IsBeingMade => Step != SoundStep.None;

    public readonly bool IsUsingAssetyard => Step is SoundStep.BuildingAssetyard or SoundStep.Cooking;

    public static SoundDraft Create()
    {
        return new SoundDraft
        {
            BuildAssetyardCommand = BuildFiles.Read(BuildFiles.BuildAssetyardCommand),
            CookCommand = BuildFiles.Read(BuildFiles.CookCommand),
            StudioFolder = BuildFiles.Read(BuildFiles.StudioFolder),
            Description = StringBounded.Create(Memory.Allocator, ChildProgram.MaximumInputBytes),
            Name = StringBounded.Create(Memory.Allocator, MaximumNameBytes),
            Question = StringBounded.Create(Memory.Allocator, ChildProgram.MaximumInputBytes),
            Answer = StringBounded.Create(Memory.Allocator, MaximumRecipeBytes),
            Prompt = StringBounded.Create(Memory.Allocator, ChildProgram.MaximumInputBytes),
            Recipe = StringBounded.Create(Memory.Allocator, MaximumRecipeBytes),
            Model = StringBounded.Create(Memory.Allocator, AnswerReader.MaximumModelBytes),
            Result = StringBounded.Create(Memory.Allocator, MaximumProblemBytes),
            Reader = AnswerReader.Create()
        };
    }

    public void Destroy()
    {
        SoundDraftFunctions.Close(this);
        Program.Destroy();
        Reader.Destroy();
        Result.Destroy();
        Model.Destroy();
        Recipe.Destroy();
        Prompt.Destroy();
        Answer.Destroy();
        Question.Destroy();
        Name.Destroy();
        Description.Destroy();
        Memory.Allocator.Free(StudioFolder);
        Memory.Allocator.Free(CookCommand);
        Memory.Allocator.Free(BuildAssetyardCommand);
        this = default;
    }
}
