// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class SoundPanel
{
    public static void Show(
        ref SoundDraft draft,
        in SoundPlayer player,
        ReadOnlySpan<byte> project)
    {
        var descriptionOptions = new EditorUiTextFieldOptions
        {
            Placeholder = "Describe a sound, then press Enter"u8,
            Icon = UiIcon.Send
        };
        var key = EditorUi.CommandField(
            "##Description"u8,
            ref draft.Description,
            descriptionOptions);
        if (key == EditorUiCommandKey.Enter)
        {
            SoundDraftFunctions.Make(ref draft, ClaudeCode.ProgramName);
        }

        ShowButtons(ref draft, player);
        ShowName(ref draft, project);
        if (draft.IsBeingMade)
        {
            EditorUi.TextWrapped(GetStepText(draft));
        }
        else if (!draft.Result.IsEmpty)
        {
            EditorUi.TextWrapped(draft.Result.AsUtf8());
        }
    }

    private static void ShowButtons(ref SoundDraft draft, in SoundPlayer player)
    {
        var playOptions = new EditorUiButtonOptions { IsDisabled = !draft.IsCooked };
        if (EditorUi.Button("Play##Sound"u8, playOptions))
        {
            player.Play();
        }

        EditorUi.SameLine();
        var stopOptions = new EditorUiButtonOptions { IsDisabled = !draft.IsBeingMade };
        if (EditorUi.Button("Stop##Sound"u8, stopOptions))
        {
            SoundDraftFunctions.Stop(ref draft);
        }
    }

    private static void ShowName(ref SoundDraft draft, ReadOnlySpan<byte> project)
    {
        var nameOptions = new EditorUiTextFieldOptions { Placeholder = "Name, such as jump"u8 };
        _ = EditorUi.TextField(
            "##Name"u8,
            ref draft.Name,
            nameOptions);
        var keepOptions = new EditorUiButtonOptions { IsDisabled = !draft.IsCooked || project.IsEmpty };
        if (EditorUi.Button("Keep in the Game"u8, keepOptions))
        {
            SoundKeeping.Keep(ref draft, project);
        }
    }

    private static ReadOnlySpan<byte> GetStepText(in SoundDraft draft)
    {
        if (draft.IsStopping)
        {
            return "Stopping..."u8;
        }

        return draft.Step switch
        {
            SoundStep.Asking when draft.Reader.Status == AnswerStatus.Retrying => "Claude can't be reached. Trying again..."u8,
            SoundStep.Asking => "Claude is describing the sound..."u8,
            _ => "Cooking the sound..."u8
        };
    }
}
