// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class SoundDraftFunctionsTests
{
    private const string SayNoIdea = "echo '{\"type\":\"stream_event\",\"event\":{\"delta\":{\"text\":\"No idea.\"}}}'\necho '{\"is_error\":false,\"type\":\"result\"}'";

    private const string WaitForSignal = "trap 'exit 0' INT\n: > waiting\ni=0\nwhile [ $i -lt 1000000 ]; do i=$((i+1)); done\n";

    [Fact]
    public void WhenASoundIsDescribed_ThenClaudesSoundIsCooked()
    {
        using var sound = new FakeSound(FakeClaude.Say("Here it is: ") + FakeClaude.Say(FakeSound.Recipe) + FakeClaude.Say(" Enjoy!") + FakeClaude.End());

        sound.Make(" A laser ");

        Assert.Equal("A laser", sound.Claude.Question);
        Assert.Contains("--safe-mode", sound.Claude.Arguments);
        Assert.Contains("--tools=", sound.Claude.Arguments);
        Assert.Equal("--no-session-persistence", sound.Claude.Arguments[^1]);
        Assert.Equal([sound.Game.FolderPath], sound.Game.GetArguments("cook"));
        Assert.Equal("{\"layers\": []}\n", sound.RawDraft);
        Assert.Equal(string.Empty, sound.Result);
        Assert.True(sound.Draft.IsCooked);
        Assert.True(sound.Draft.IsNew);
    }

    [Theory]
    [InlineData("", "", "", "Claude Code ended before its answer did. Its messages are in DNA Studio's terminal.")]
    [InlineData("No idea.", "", "", "Claude didn't answer with a sound. Describe it in another way.")]
    [InlineData(FakeSound.Recipe, "exit 1", "", "Assetyard, which cooks the sound, couldn't be built. The errors are in DNA Studio's terminal.")]
    [InlineData(FakeSound.Recipe, "", "exit 1", "Claude's sound couldn't be cooked. The errors are in DNA Studio's terminal. Try again, or describe it in another way.")]
    public void WhenAStepFails_ThenThereIsNoSoundAndTheProblemIsShown(
        string answer,
        string assetyard,
        string cook,
        string problem)
    {
        var claude = answer.Length == 0 ? string.Empty : FakeClaude.Say(answer) + FakeClaude.End();
        using var sound = new FakeSound(
            claude,
            assetyard,
            cook);

        sound.Make("A laser");

        Assert.Equal(problem, sound.Result);
        Assert.False(sound.Draft.IsCooked);
    }

    [Fact]
    public void GivenASoundThatCannotBeCooked_WhenItEnds_ThenAnotherThatCanIsInItsPlace()
    {
        using var sound = new FakeSound(
            FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End(),
            string.Empty,
            "exit 1");

        sound.Make("A laser");

        Assert.Contains("\"wave\": \"sine\"", sound.RawDraft, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGameThatBuildsAssetyard_WhenClaudeHasAnswered_ThenTheSoundWaits()
    {
        using var sound = new FakeSound(FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End());
        sound.Describe("A laser");
        sound.UpdateUntil(SoundStep.BuildingAssetyard);

        SoundDraftFunctions.Update(ref sound.Draft, false);

        Assert.False(sound.Draft.Program.IsAlive);
        Assert.Equal(SoundStep.BuildingAssetyard, sound.Draft.Step);
    }

    [Fact]
    public void GivenASoundThatWaits_WhenItIsStopped_ThenItIsNotCooked()
    {
        using var sound = new FakeSound(FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End());
        sound.Describe("A laser");
        sound.UpdateUntil(SoundStep.BuildingAssetyard);

        SoundDraftFunctions.Stop(ref sound.Draft);
        sound.UpdateUntilItEnds();

        Assert.Equal("The sound was stopped.", sound.Result);
        Assert.False(sound.Game.HasStarted("assetyard"));
    }

    [Fact]
    public void GivenAQuestion_WhenItIsStopped_ThenClaudeEndsAndNothingIsCooked()
    {
        using var sound = new FakeSound(WaitForSignal);
        sound.Describe("A laser");
        sound.Claude.WaitForFile("waiting");

        SoundDraftFunctions.Stop(ref sound.Draft);
        sound.UpdateUntilItEnds();

        Assert.Equal("The sound was stopped.", sound.Result);
        Assert.False(sound.Game.HasStarted("assetyard"));
    }

    [Fact]
    public void WhenTheSignInIsNotAccepted_ThenClaudeIsStoppedAndTheProblemIsShown()
    {
        using var sound = new FakeSound("echo '{\"type\":\"system\",\"subtype\":\"api_retry\",\"error\":\"authentication_failed\"}'\n" + WaitForSignal);

        sound.Make("A laser");

        Assert.StartsWith("Anthropic didn't accept Claude Code's sign-in.", sound.Result, StringComparison.Ordinal);
        Assert.DoesNotContain("stopped", sound.Result, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenClaudesArgumentsAreWritten_ThenWindowsAllowsThem()
    {
        Framework.Tests.TestMemory.InitializeShared();
        var arguments = StringBounded.Create(Memory.Allocator, ChildProgram.MaximumArgumentBytes);

        SoundDraftFunctions.WriteArguments("claude"u8, arguments);

        Assert.True(arguments.AsUtf8().EndsWith("\n--no-session-persistence"u8));
        Assert.False(arguments.AsUtf8().Contains((byte)'"'));
        arguments.Destroy();
    }

    [Theory]
    [InlineData("exit 1", "Claude Code ended before its answer did. Its messages are in DNA Studio's terminal.")]
    [InlineData(SayNoIdea, "Claude didn't answer with a sound. Describe it in another way.")]
    public void GivenASound_WhenTheNextOneFails_ThenTheFirstIsStillThere(string claude, string problem)
    {
        using var sound = new FakeSound("if [ -e again ]; then\n" + claude + "\nexit 0\nfi\n: > again\n" + FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End());
        sound.Make("A laser");

        sound.Make("A horn");

        Assert.Equal(problem, sound.Result);
        Assert.True(sound.Draft.IsCooked);
        Assert.True(sound.Draft.Prompt.AsUtf8().SequenceEqual("A laser"u8));
        Assert.True(sound.Draft.Recipe.AsUtf8().SequenceEqual("{\"layers\": []}\n"u8));
    }

    [Fact]
    public void GivenASound_WhenTheNextOneCannotBeCooked_ThenTheFirstIsInItsPlace()
    {
        var other = FakeClaude.Say("{\\\"layers\\\": [1]}") + FakeClaude.End();
        using var sound = new FakeSound(
            "if [ -e again ]; then\n" + other + "exit 0\nfi\n: > again\n" + FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End(),
            string.Empty,
            "if [ -e again ]; then exit 1; fi\n: > again");
        sound.Make("A laser");

        sound.Make("A horn");

        Assert.StartsWith("Claude's sound couldn't be cooked.", sound.Result, StringComparison.Ordinal);
        Assert.True(sound.Draft.IsCooked);
        Assert.Equal("{\"layers\": []}\n", sound.RawDraft);
    }

    [Fact]
    public void WhenTheAnswerIsTooLong_ThenItIsNotCooked()
    {
        using var sound = new FakeSound(FakeClaude.Say(FakeSound.Recipe) + FakeClaude.Say(new string('a', 20_000)) + FakeClaude.End());

        sound.Make("A laser");

        Assert.Equal("Claude didn't answer with a sound. Describe it in another way.", sound.Result);
        Assert.False(sound.Game.HasStarted("assetyard"));
    }

    [Fact]
    public unsafe void GivenAReplay_WhenASoundIsDescribed_ThenClaudeIsNotAsked()
    {
        using var sound = new FakeSound(FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End());
        _ = App.IsReplaying;
        ref var state = ref *Memory.GetSharedState<AppSharedState>("App"u8, out _);
        state.IsReplaying = true;

        sound.Describe("A laser");
        state.IsReplaying = false;

        Assert.False(sound.Draft.IsBeingMade);
        Assert.Equal("Claude isn't asked in a replay, because each question costs money.", sound.Result);
    }

    [Fact]
    public void GivenASound_WhenAnotherIsMade_ThenItTakesItsPlace()
    {
        using var sound = new FakeSound(FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End());
        sound.Make("A laser");

        sound.Make("A horn");

        Assert.True(sound.Draft.Prompt.AsUtf8().SequenceEqual("A horn"u8));
        Assert.True(sound.Draft.Recipe.AsUtf8().SequenceEqual("{\"layers\": []}\n"u8));
        Assert.True(sound.Draft.Model.AsUtf8().SequenceEqual("claude-test"u8));
    }

    [Fact]
    public void GivenASoundThatIsCooking_WhenItIsStopped_ThenOneThatCooksIsInItsPlace()
    {
        using var sound = new FakeSound(
            FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End(),
            string.Empty,
            WaitForSignal);
        StartCooking(sound);

        SoundDraftFunctions.Stop(ref sound.Draft);
        sound.UpdateUntilItEnds();

        Assert.Equal("The sound was stopped.", sound.Result);
        Assert.False(sound.Draft.IsCooked);
        Assert.Contains("\"wave\": \"sine\"", sound.RawDraft, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASoundThatIsCooking_WhenDnaStudioCloses_ThenOneThatCooksIsInItsPlace()
    {
        using var sound = new FakeSound(
            FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End(),
            string.Empty,
            WaitForSignal);
        StartCooking(sound);

        sound.Draft.Destroy();

        Assert.Contains("\"wave\": \"sine\"", sound.RawDraft, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASoundThatIsBeingMade_WhenAnotherIsDescribed_ThenTheFirstGoesOn()
    {
        using var sound = new FakeSound(FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End());
        sound.Describe("A laser");

        sound.Describe("A horn");
        sound.UpdateUntilItEnds();

        Assert.Equal("A laser", sound.Claude.Question);
        Assert.True(sound.Draft.Prompt.AsUtf8().SequenceEqual("A laser"u8));
    }

    [Fact]
    public void WhenClaudeCodeIsNotThere_ThenTheProblemSaysHowToGetIt()
    {
        using var sound = new FakeSound(string.Empty);
        _ = sound.Draft.Description.Append("A laser"u8);

        SoundDraftFunctions.Make(ref sound.Draft, "no-such-claude"u8);

        Assert.Contains("Install Claude Code for the terminal", sound.Result, StringComparison.Ordinal);
        Assert.False(sound.Draft.IsBeingMade);
    }

    [Fact]
    public void WhenADraftIsCreated_ThenItHasTheFilesThatTheBuildWrote()
    {
        Framework.Tests.TestMemory.InitializeShared();

        var draft = SoundDraft.Create();

        Assert.True(draft.IsAlive);
        Assert.True(draft.CookCommand.Bytes.IndexOf("\ncook"u8) >= 0);
        Assert.True(draft.StudioFolder.Bytes.TrimEnd("\r\n"u8).EndsWith("Dna.Studio"u8));
        draft.Destroy();
    }

    private static void StartCooking(FakeSound sound)
    {
        sound.Describe("A laser");
        sound.UpdateUntil(SoundStep.BuildingAssetyard);
        sound.UpdateUntil(SoundStep.Cooking);
        sound.WaitForGameFile("waiting");
        Assert.Equal("{\"layers\": []}\n", sound.RawDraft);
    }
}
