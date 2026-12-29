// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class ChatPanel
{
    public static void Show(ref Chat chat)
    {
        EditorUi.Text("Assistant"u8, UiTextStyle.Heading);
        ShowDraft(ref chat);
        ShowButtons(ref chat);
        if (!chat.Problem.IsEmpty)
        {
            EditorUi.TextWrapped(chat.Problem.AsUtf8());
        }

        for (var i = chat.Messages.Count - 2; i >= 0; i -= 2)
        {
            var isAnswering = chat.IsAnswering && i == chat.Messages.Count - 2;
            ShowExchange(
                ref chat,
                i,
                isAnswering);
        }
    }

    private static void ShowDraft(ref Chat chat)
    {
        var fieldOptions = new EditorUiTextFieldOptions
        {
            Placeholder = "Ask Claude, then press Enter"u8,
            Icon = UiIcon.Send
        };
        var key = EditorUi.CommandField(
            "##Message"u8,
            ref chat.Draft,
            fieldOptions);
        if (key == EditorUiCommandKey.Enter)
        {
            ChatFunctions.Send(ref chat, ClaudeCode.ProgramName);
        }
    }

    private static void ShowButtons(ref Chat chat)
    {
        var stopOptions = new EditorUiButtonOptions { IsDisabled = !chat.IsAnswering };
        if (EditorUi.Button("Stop##Chat"u8, stopOptions))
        {
            ChatFunctions.Stop(ref chat);
        }

        EditorUi.SameLine();
        var newChatOptions = new EditorUiButtonOptions { IsDisabled = chat.Messages.IsEmpty };
        if (EditorUi.Button("New chat"u8, newChatOptions))
        {
            ChatFunctions.Clear(ref chat);
        }

        EditorUi.TextWrapped("Claude is an AI and can be wrong. The newest answer is at the top."u8);
    }

    private static void ShowExchange(
        ref Chat chat,
        int questionIndex,
        bool isAnswering)
    {
        ref var question = ref chat.Messages[questionIndex];
        ref var answer = ref chat.Messages[questionIndex + 1];
        EditorUi.Separator();
        EditorUi.Text("You"u8, UiTextStyle.Heading);
        EditorUi.TextWrapped(chat.GetText(question), ref question.Size);
        EditorUi.Text("Claude"u8, UiTextStyle.Heading);
        if (answer.Length > 0)
        {
            EditorUi.TextWrapped(chat.GetText(answer), ref answer.Size);
        }
        else
        {
            EditorUi.Text(isAnswering ? GetStatusText(chat.Reader.Status) : "Not answered."u8);
        }
    }

    private static ReadOnlySpan<byte> GetStatusText(AnswerStatus status)
    {
        return status switch
        {
            AnswerStatus.Thinking => "Thinking..."u8,
            AnswerStatus.Retrying => "Claude can't be reached. Trying again..."u8,
            _ => "Waiting for Claude..."u8
        };
    }
}
