// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class SoundDraftFunctions
{
    private const int ReadBytes = 4096;

    private static ReadOnlySpan<byte> RawPath => "/assets/raw/draft.sound.json"u8;

    private static ReadOnlySpan<byte> LineEnd => "\n"u8;

    private static ReadOnlySpan<byte> NoSessionArgument => "\n--no-session-persistence"u8;

    private static ReadOnlySpan<byte> RecipeThatCooks =>
        "{ \"layers\": [{ \"wave\": \"sine\", \"startHertz\": 440, \"seconds\": 0.1, \"volume\": 0.1 }] }\n"u8;

    private static ReadOnlySpan<byte> SystemPrompt =>
        "You design sound effects for a game. The person describes one sound. Answer with only a JSON object, without Markdown or an explanation. It has one property, layers, which is an array of 1 to 16 objects that play together. Put each of them on a line of its own. Each has wave (the text sine, triangle, square, saw or noise), startHertz (20 to 20000), seconds (above 0, up to 10) and volume (above 0, up to 1). It can also have endHertz (20 to 20000), which the pitch glides to, delaySeconds (0 to 10), when it starts, and fadeInSeconds, how long it takes to get loud, which is at most its seconds. Those are numbers, and there are no other properties. For noise, startHertz and endHertz are how bright it is. Each layer fades out until its end by itself. The volumes add up to 0.6 at most, and square and saw sound louder than sine and triangle. Most effects take 0.05 to 0.5 seconds and 2 to 4 layers: use noise for air, impacts and explosions, falling pitch for hits and shots, rising pitch for jumps and pickups, and delays for a sound with several notes. For example, a jump is a triangle from 190 to 460 hertz for 0.18 seconds at volume 0.2, with noise from 500 to 2500 hertz for 0.12 seconds at volume 0.1."u8;

    public static void Make(ref SoundDraft draft, ReadOnlySpan<byte> programName)
    {
        var description = draft.Description.AsUtf8().Trim((byte)' ');
        if (description.IsEmpty || draft.IsBeingMade)
        {
            return;
        }

        draft.Result.Clear();
        if (Game.IsReplaying)
        {
            _ = draft.Result.Append("Claude isn't asked in a replay, because each question costs money."u8);
            return;
        }

        var arguments = Memory.LocalStack.CreateStringBounded(ChildProgram.MaximumArgumentBytes);
        WriteArguments(programName, arguments);
        var options = new ChildProgramOptions
        {
            Input = description,
            IsOutputRead = true
        };
        var started = ChildProgram.Create(arguments.AsUtf8(), options);
        arguments.Destroy();
        if (started.IsError)
        {
            _ = draft.Result.Append(started.Error);
            _ = draft.Result.Append(ClaudeCode.NotStartedProblem);
            return;
        }

        draft.Question.Clear();
        _ = draft.Question.Append(description);
        draft.Answer.Clear();
        draft.Reader.Clear();
        draft.Program = started.Value;
        draft.Step = SoundStep.Asking;
    }

    public static void Update(ref SoundDraft draft, bool isAssetyardFree)
    {
        if (!draft.IsBeingMade)
        {
            return;
        }

        if (!draft.Program.IsAlive)
        {
            WaitForAssetyard(ref draft, isAssetyardFree);
            return;
        }

        var hasEnded = draft.Program.HasEnded(out var exitCode);
        var isRead = draft.Step != SoundStep.Asking || TryReadAnswer(ref draft);
        if (!hasEnded || !isRead)
        {
            return;
        }

        draft.Program.Destroy();
        if (draft.IsStopping)
        {
            End(ref draft, draft.Result.IsEmpty ? "The sound was stopped."u8 : default);
            return;
        }

        switch (draft.Step)
        {
            case SoundStep.Asking:
                ReadRecipe(ref draft);
                break;
            case SoundStep.BuildingAssetyard when exitCode != 0:
                End(ref draft, "Assetyard, which cooks the sound, couldn't be built. The errors are in DNA Studio's terminal."u8);
                break;
            case SoundStep.BuildingAssetyard:
                StartCooking(ref draft);
                break;
            default:
                EndCooking(ref draft, exitCode);
                break;
        }
    }

    public static void Stop(ref SoundDraft draft)
    {
        if (!draft.IsBeingMade)
        {
            return;
        }

        draft.IsStopping = true;
        draft.Program.Stop();
    }

    public static void Close(in SoundDraft draft)
    {
        draft.Program.Stop();
        if (draft.Step == SoundStep.Cooking)
        {
            RestoreRaw(draft);
        }
    }

    internal static void WriteArguments(ReadOnlySpan<byte> programName, StringBounded arguments)
    {
        _ = arguments.Append(programName);
        _ = arguments.Append(ClaudeCode.Arguments);
        _ = arguments.Append(SystemPrompt);
        _ = arguments.Append(NoSessionArgument);
    }

    private static void WaitForAssetyard(ref SoundDraft draft, bool isAssetyardFree)
    {
        if (draft.IsStopping)
        {
            End(ref draft, "The sound was stopped."u8);
        }
        else if (isAssetyardFree)
        {
            StartProgram(ref draft, draft.BuildAssetyardCommand.Bytes);
        }
    }

    private static bool TryReadAnswer(ref SoundDraft draft)
    {
        Span<byte> received = stackalloc byte[ReadBytes];
        var length = draft.Program.ReadOutput(received, out var hasOutputEnded);
        while (length > 0)
        {
            if (!draft.IsStopping)
            {
                AnswerFunctions.Read(
                    ref draft.Reader,
                    received[..length],
                    draft.Answer,
                    draft.Result);
            }

            length = draft.Program.ReadOutput(received, out hasOutputEnded);
        }

        if (!draft.Result.IsEmpty && !draft.Reader.IsDone && !draft.IsStopping)
        {
            Stop(ref draft);
        }

        return hasOutputEnded || draft.IsStopping || draft.Reader.IsDone;
    }

    private static void ReadRecipe(ref SoundDraft draft)
    {
        if (!draft.Result.IsEmpty)
        {
            End(ref draft, default);
            return;
        }

        if (!draft.Reader.IsDone)
        {
            End(ref draft, "Claude Code ended before its answer did. Its messages are in DNA Studio's terminal."u8);
            return;
        }

        var answer = draft.Answer.AsUtf8();
        var start = answer.IndexOf((byte)'{');
        var end = answer.LastIndexOf((byte)'}') + 1;
        if (start < 0 || end <= start || draft.Reader.IsFull)
        {
            End(ref draft, "Claude didn't answer with a sound. Describe it in another way."u8);
            return;
        }

        draft.Answer.Remove(end, answer.Length - end);
        draft.Answer.Remove(0, start);
        _ = draft.Answer.Append(LineEnd);
        draft.Step = SoundStep.BuildingAssetyard;
    }

    private static void StartCooking(ref SoundDraft draft)
    {
        if (!TryWriteRaw(draft, draft.Answer.AsUtf8()))
        {
            End(ref draft, default);
            return;
        }

        var folder = GetStudioFolder(draft);
        var command = draft.CookCommand.Bytes.TrimEnd("\r\n"u8);
        var arguments = Memory.LocalStack.CreateStringBounded(command.Length + LineEnd.Length + folder.Length);
        _ = arguments.Append(command);
        _ = arguments.Append(LineEnd);
        _ = arguments.Append(folder);
        draft.Step = SoundStep.Cooking;
        StartProgram(ref draft, arguments.AsUtf8());
        arguments.Destroy();
    }

    private static void EndCooking(ref SoundDraft draft, int exitCode)
    {
        if (exitCode != 0)
        {
            End(ref draft, "Claude's sound couldn't be cooked. The errors are in DNA Studio's terminal. Try again, or describe it in another way."u8);
            return;
        }

        Copy(draft.Question, draft.Prompt);
        Copy(draft.Answer, draft.Recipe);
        Copy(draft.Reader.Model, draft.Model);
        draft.IsCooked = true;
        draft.IsNew = true;
        draft.Step = SoundStep.None;
    }

    private static void StartProgram(ref SoundDraft draft, ReadOnlySpan<byte> arguments)
    {
        var started = ChildProgram.Create(arguments);
        if (started.IsError)
        {
            End(ref draft, default);
            _ = draft.Result.Append(started.Error);
            return;
        }

        draft.Program = started.Value;
    }

    private static void Copy(StringBounded from, StringBounded to)
    {
        to.Clear();
        _ = to.Append(from.AsUtf8());
    }

    private static void End(ref SoundDraft draft, ReadOnlySpan<byte> result)
    {
        if (draft.Step == SoundStep.Cooking)
        {
            RestoreRaw(draft);
        }

        _ = draft.Result.Append(result);
        draft.IsStopping = false;
        draft.Step = SoundStep.None;
    }

    private static ReadOnlySpan<byte> GetStudioFolder(in SoundDraft draft)
    {
        return draft.StudioFolder.Bytes.TrimEnd("\r\n"u8);
    }

    private static void RestoreRaw(in SoundDraft draft)
    {
        _ = TryWriteRaw(draft, draft.IsCooked ? draft.Recipe.AsUtf8() : RecipeThatCooks);
    }

    private static bool TryWriteRaw(in SoundDraft draft, ReadOnlySpan<byte> recipe)
    {
        var folder = GetStudioFolder(draft);
        var path = Memory.LocalStack.CreateStringBounded(folder.Length + RawPath.Length);
        _ = path.Append(folder);
        _ = path.Append(RawPath);
        var written = Files.Replace(FileFolder.System, path.AsUtf8(), recipe);
        path.Destroy();
        if (written.IsError)
        {
            _ = draft.Result.Append(written.Error);
        }

        return !written.IsError;
    }
}
