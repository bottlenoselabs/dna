// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class ChatPanel
{
    private const int TimeBytes = 5;

    private static readonly EditorUiTextOptions BodyText = new() { Style = UiTextStyle.Body };
    private static readonly EditorUiTextOptions MutedText = new() { Color = EditorUiTextColor.Muted };

    public static void Show(
        ref Chat chat,
        ref FrameCapture capture,
        ref GameRun run)
    {
        if (chat.ShownMessageCount != chat.Messages.Count)
        {
            chat.ShownMessageCount = chat.Messages.Count;
            EditorUi.ScrollToEnd();
        }

        ShowMessages(ref chat);
        EditorUi.WindowFooter();
        FrameCaptureView.Show(ref capture, ref run);
        ShowComposer(
            ref chat,
            ref capture,
            ref run);
    }

    public static void ShowNewChatQuestion(ref Chat chat)
    {
        if (!EditorUi.BeginDialog("Start a new chat?"u8, ref chat.IsNewChatAsked))
        {
            return;
        }

        EditorUi.Text("The messages in this one are deleted from DNA Studio."u8, UiTextStyle.Body);
        if (EditorUi.DialogButton("Cancel"u8))
        {
            chat.IsNewChatAsked = false;
        }

        var deleteOptions = new EditorUiButtonOptions { Kind = EditorUiButtonKind.Danger };
        if (EditorUi.DialogButton("Delete messages"u8, deleteOptions))
        {
            ChatFunctions.Clear(ref chat);
            chat.IsNewChatAsked = false;
        }

        EditorUi.EndDialog();
    }

    private static void ShowMessages(ref Chat chat)
    {
        if (chat.Messages.IsEmpty)
        {
            var emptyOptions = new EditorUiTextOptions
            {
                Style = UiTextStyle.Body,
                Color = EditorUiTextColor.Muted
            };
            EditorUi.TextWrapped("Ask Claude about making your game. Claude can't see the game or its files, so say what it needs to know."u8, emptyOptions);
            return;
        }

        for (var i = 0; i < chat.Messages.Count; i++)
        {
            if (i > 0)
            {
                EditorUi.Gap();
            }

            if (chat.Messages[i].Role == ChatRole.User)
            {
                ShowQuestion(ref chat, i);
            }
            else
            {
                ShowAnswer(ref chat, i);
            }
        }
    }

    private static void ShowQuestion(ref Chat chat, int index)
    {
        ref var question = ref chat.Messages[index];
        EditorUi.BeginCard(question.CardHeight);
        EditorUi.Text("You"u8, UiTextStyle.LabelStrong);
        ShowTime(question.Time);
        EditorUi.TextWrapped(
            chat.GetText(question),
            ref question.Size,
            BodyText);
        question.CardHeight = EditorUi.EndCard();
    }

    private static void ShowAnswer(ref Chat chat, int index)
    {
        ref var answer = ref chat.Messages[index];
        var isLast = index == chat.Messages.Count - 1;
        var isAnswering = isLast && chat.IsAnswering;
        var isStopping = isLast && chat.IsStopping && answer.Ending == AnswerEnding.Stopped;
        var iconOptions = new EditorUiTextOptions
        {
            Color = EditorUiTextColor.Muted,
            Icon = UiIcon.Assistant
        };
        EditorUi.Text(default, iconOptions);
        EditorUi.SameLine();
        EditorUi.Text("Assistant"u8, UiTextStyle.LabelStrong);
        EditorUi.SameLine();
        EditorUi.Tag("AI"u8);
        ShowTime(answer.Time);
        if (isAnswering)
        {
            EditorUi.Spinner(GetStepText(chat, answer));
            EditorUi.ProgressBar();
        }
        else if (isStopping)
        {
            EditorUi.Text("Stopping... If it doesn't stop, press Stop again."u8, MutedText);
        }
        else
        {
            ShowEnding(chat, answer, isLast);
        }

        if (answer.Length > 0)
        {
            EditorUi.TextWrapped(
                chat.GetText(answer),
                ref answer.Size,
                BodyText);
        }

        if (isLast && chat.Program.IsAlive)
        {
            ShowStop(ref chat);
        }
        else if (isLast && ChatFunctions.CanRetry(chat))
        {
            ShowRetry(ref chat);
        }
    }

    private static void ShowEnding(
        in Chat chat,
        in ChatMessage answer,
        bool isLast)
    {
        switch (answer.Ending)
        {
            case AnswerEnding.Whole:
                var wholeOptions = new EditorUiTextOptions
                {
                    Color = EditorUiTextColor.Success,
                    Icon = UiIcon.Success
                };
                EditorUi.Text("Answered"u8, wholeOptions);
                break;
            case AnswerEnding.Stopped:
                EditorUi.Text("Stopped"u8, MutedText);
                break;
            case AnswerEnding.Failed:
                var failedOptions = new EditorUiTextOptions
                {
                    Color = EditorUiTextColor.Error,
                    Icon = UiIcon.Error
                };
                var earlierProblem = answer.Length > 0 ? "The answer was cut off."u8 : "Not answered."u8;
                EditorUi.TextWrapped(isLast ? chat.Problem.ToStringSpan() : earlierProblem, failedOptions);
                break;
        }
    }

    private static void ShowTime(DateTime time)
    {
        if (time == default)
        {
            return;
        }

        var text = Memory.LocalStack.CreateStringBounded(TimeBytes);
        _ = text.AppendFormat("{0:HH:mm}"u8, time);
        var options = new EditorUiTextOptions
        {
            Style = UiTextStyle.Value,
            Color = EditorUiTextColor.Muted
        };
        EditorUi.SameLine();
        EditorUi.Text(text, options);
        text.Destroy();
    }

    private static void ShowStop(ref Chat chat)
    {
        var stopOptions = new EditorUiButtonOptions { Icon = UiIcon.Stop };
        if (EditorUi.Button("Stop"u8, stopOptions))
        {
            ChatFunctions.Stop(ref chat);
        }
    }

    private static void ShowRetry(ref Chat chat)
    {
        var retryOptions = new EditorUiButtonOptions
        {
            Kind = EditorUiButtonKind.Ghost,
            Icon = UiIcon.Refresh
        };
        if (EditorUi.Button("Retry"u8, retryOptions))
        {
            ChatFunctions.Retry(ref chat, ClaudeCode.ProgramName);
        }
    }

    private static void ShowComposer(
        ref Chat chat,
        ref FrameCapture capture,
        ref GameRun run)
    {
        var fieldOptions = new EditorUiTextFieldOptions
        {
            Placeholder = "Ask Claude"u8,
            RowCount = 2
        };
        var key = EditorUi.CommandField(
            "##Message"u8,
            ref chat.Draft,
            fieldOptions);
        var newChatOptions = new EditorUiButtonOptions
        {
            Kind = EditorUiButtonKind.Ghost,
            IsDisabled = chat.Messages.IsEmpty
        };
        chat.IsNewChatAsked |= EditorUi.Button("New chat"u8, newChatOptions);
        EditorUi.SameLine();
        if (!capture.Picture.IsAlive)
        {
            FrameCaptureView.ShowCapture(ref capture, ref run);
            EditorUi.SameLine();
        }

        if (ChatFunctions.HasRoom(chat))
        {
            EditorUi.Text(chat.Program.IsAlive ? "Send the next message when Claude is done"u8 : "Ctrl+Enter sends"u8, MutedText);
        }
        else
        {
            var fullOptions = new EditorUiTextOptions
            {
                Color = EditorUiTextColor.Error,
                Icon = UiIcon.Error
            };
            EditorUi.Text("This chat is full. Start a new one."u8, fullOptions);
        }

        EditorUi.SameLine();
        var sendOptions = new EditorUiButtonOptions
        {
            Kind = EditorUiButtonKind.Primary,
            Icon = UiIcon.Send,
            IsDisabled = !ChatFunctions.CanSend(chat),
            IsTrailing = true
        };
        var isSent = EditorUi.Button("Send"u8, sendOptions);
        if (isSent || key == EditorUiCommandKey.Enter)
        {
            ChatFunctions.Send(ref chat, ClaudeCode.ProgramName);
        }

        EditorUi.TextWrapped("AI assistant. Claude can be wrong."u8, MutedText);
    }

    private static StringSpan GetStepText(in Chat chat, in ChatMessage answer)
    {
        if (chat.Reader.Status == AnswerStatus.Retrying && answer.Length == 0)
        {
            return "Claude can't be reached. Trying again..."u8;
        }

        if (answer.Length > 0)
        {
            return "Answering..."u8;
        }

        return chat.Reader.Status == AnswerStatus.Thinking ? "Thinking..."u8 : "Waiting for Claude..."u8;
    }
}
