// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class ChatPanel
{
    private const int TimeBytes = 5;
    private const int FrameTimeBytes = 32;
    private const int SizeBytes = 32;
    private const float FramePictureHeight = 120;

    private static readonly StudioUiTextOptions BodyText = new() { Style = UiTextStyle.Body };
    private static readonly StudioUiTextOptions MutedText = new() { Color = StudioUiTextColor.Muted };

    public static void Show(ref Chat chat, in GameRun run)
    {
        if (chat.ShownMessageCount != chat.Messages.Count || chat.ShownFrameTime != chat.Frame.Time)
        {
            chat.ShownMessageCount = chat.Messages.Count;
            chat.ShownFrameTime = chat.Frame.Time;
            StudioUi.ScrollToEnd();
        }

        ShowMessages(ref chat);
        if (chat.Frame.Picture.IsAlive)
        {
            StudioUi.Gap();
            ShowFrame(ref chat.Frame, run);
        }

        StudioUi.WindowFooter();
        if (!chat.Frame.Picture.IsAlive && GpuSharedTextures.IsSupported)
        {
            ShowCapture(ref chat.Frame, run);
        }

        ShowComposer(ref chat);
    }

    public static void ShowNewChatQuestion(ref Chat chat)
    {
        if (!StudioUi.BeginDialog("Start a new chat?"u8, ref chat.IsNewChatAsked))
        {
            return;
        }

        StudioUi.Text("The messages in this one are deleted from DNA Studio."u8, UiTextStyle.Body);
        if (StudioUi.DialogButton("Cancel"u8))
        {
            chat.IsNewChatAsked = false;
        }

        var deleteOptions = new StudioUiButtonOptions { Kind = StudioUiButtonKind.Danger };
        if (StudioUi.DialogButton("Delete messages"u8, deleteOptions))
        {
            ChatFunctions.Clear(ref chat);
            chat.IsNewChatAsked = false;
        }

        StudioUi.EndDialog();
    }

    private static void ShowMessages(ref Chat chat)
    {
        if (chat.Messages.IsEmpty)
        {
            var emptyOptions = new StudioUiTextOptions
            {
                Style = UiTextStyle.Body,
                Color = StudioUiTextColor.Muted
            };
            var hint = GpuSharedTextures.IsSupported
                ? "Ask Claude about making your game. Claude can't see the game or its files, so capture a frame, or say what it needs to know."u8
                : "Ask Claude about making your game. Claude can't see the game or its files, so say what it needs to know."u8;
            StudioUi.TextWrapped(hint, emptyOptions);
            return;
        }

        for (var i = 0; i < chat.Messages.Count; i++)
        {
            if (i > 0)
            {
                StudioUi.Gap();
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
        StudioUi.BeginCard(question.CardHeight);
        StudioUi.Text("You"u8, UiTextStyle.LabelStrong);
        ShowTime(question.Time);
        if (question.FrameTime != default)
        {
            var frame = Memory.LocalStack.CreateStringBounded(FrameTimeBytes);
            _ = frame.AppendFormat("Frame {0:HH:mm:ss}"u8, question.FrameTime);
            StudioUi.Tag(frame);
            frame.Destroy();
        }

        StudioUi.TextWrapped(
            chat.GetText(question),
            ref question.Size,
            BodyText);
        question.CardHeight = StudioUi.EndCard();
    }

    private static void ShowAnswer(ref Chat chat, int index)
    {
        ref var answer = ref chat.Messages[index];
        var isLast = index == chat.Messages.Count - 1;
        var isAnswering = isLast && chat.IsAnswering;
        var isStopping = isLast && chat.IsStopping && answer.Ending == AnswerEnding.Stopped;
        var iconOptions = new StudioUiTextOptions
        {
            Color = StudioUiTextColor.Muted,
            Icon = UiIcon.Assistant
        };
        StudioUi.Text(default, iconOptions);
        StudioUi.SameLine();
        StudioUi.Text("Assistant"u8, UiTextStyle.LabelStrong);
        StudioUi.SameLine();
        StudioUi.Tag("AI"u8);
        ShowTime(answer.Time);
        if (isAnswering)
        {
            StudioUi.Spinner(GetStepText(chat, answer));
            StudioUi.ProgressBar();
        }
        else if (isStopping)
        {
            StudioUi.Text("Stopping... If it doesn't stop, press Stop again."u8, MutedText);
        }
        else
        {
            ShowEnding(chat, answer, isLast);
        }

        if (answer.Length > 0)
        {
            StudioUi.TextWrapped(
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
                var wholeOptions = new StudioUiTextOptions
                {
                    Color = StudioUiTextColor.Success,
                    Icon = UiIcon.Success
                };
                StudioUi.Text("Answered"u8, wholeOptions);
                break;
            case AnswerEnding.Stopped:
                StudioUi.Text("Stopped"u8, MutedText);
                break;
            case AnswerEnding.Failed:
                var failedOptions = new StudioUiTextOptions
                {
                    Color = StudioUiTextColor.Error,
                    Icon = UiIcon.Error
                };
                var earlierProblem = answer.Length > 0 ? "The answer was cut off."u8 : "Not answered."u8;
                StudioUi.TextWrapped(isLast ? chat.Problem.ToStringSpan() : earlierProblem, failedOptions);
                break;
        }
    }

    private static void ShowTime(LocalTime time)
    {
        if (time == default)
        {
            return;
        }

        var text = Memory.LocalStack.CreateStringBounded(TimeBytes);
        _ = text.AppendFormat("{0:HH:mm}"u8, time);
        var options = new StudioUiTextOptions
        {
            Style = UiTextStyle.Value,
            Color = StudioUiTextColor.Muted
        };
        StudioUi.SameLine();
        StudioUi.Text(text, options);
        text.Destroy();
    }

    private static void ShowStop(ref Chat chat)
    {
        var stopOptions = new StudioUiButtonOptions { Icon = UiIcon.Stop };
        if (StudioUi.Button("Stop"u8, stopOptions))
        {
            ChatFunctions.Stop(ref chat);
        }
    }

    private static void ShowRetry(ref Chat chat)
    {
        var retryOptions = new StudioUiButtonOptions
        {
            Kind = StudioUiButtonKind.Ghost,
            Icon = UiIcon.Refresh
        };
        if (StudioUi.Button("Retry"u8, retryOptions))
        {
            ChatFunctions.Retry(ref chat, ClaudeCode.ProgramName);
        }
    }

    private static void ShowCapture(ref CapturedFrame frame, in GameRun run)
    {
        var options = new StudioUiButtonOptions
        {
            Icon = UiIcon.Capture,
            IsDisabled = !CapturedFrameFunctions.CanCapture(run)
        };
        frame.IsCaptureAsked |= StudioUi.Button("Capture frame"u8, options);
        StudioUi.Tooltip(options.IsDisabled ? "A game has to be shown in DNA Studio"u8 : "Pauses the game and shows its frame here (F1)"u8);
        if (frame.HasFailed)
        {
            var failedOptions = new StudioUiTextOptions
            {
                Color = StudioUiTextColor.Error,
                Icon = UiIcon.Error
            };
            StudioUi.TextWrapped("The frame couldn't be captured. DNA Studio's terminal says why."u8, failedOptions);
        }
    }

    private static void ShowFrame(ref CapturedFrame frame, in GameRun run)
    {
        ShowPause(run);
        ShowPicture(frame);
        var captureOptions = new StudioUiButtonOptions
        {
            Kind = StudioUiButtonKind.Ghost,
            Icon = UiIcon.Capture,
            IsDisabled = !CapturedFrameFunctions.CanCapture(run)
        };
        frame.IsCaptureAsked |= StudioUi.Button("Retake"u8, captureOptions);
        StudioUi.SameLine();
        var removeOptions = new StudioUiButtonOptions
        {
            Kind = StudioUiButtonKind.Ghost,
            Icon = UiIcon.Close
        };
        frame.IsRemoveAsked |= StudioUi.Button("Remove"u8, removeOptions);
        StudioUi.Text("Claude gets this frame with your next message."u8, MutedText);
    }

    private static void ShowPause(in GameRun run)
    {
        if (!run.CanPause || run.Connection.State != GameClockState.Paused)
        {
            return;
        }

        StatusBar.ShowPause(run.Connection);
        StudioUi.SameLine();
        var options = new StudioUiButtonOptions
        {
            Icon = UiIcon.Play,
            IsTrailing = true
        };
        if (StudioUi.Button("Resume"u8, options))
        {
            GameRunFunctions.Ask(run, GameConnectionFunctions.ResumeRequest);
        }
    }

    private static void ShowPicture(in CapturedFrame frame)
    {
        var time = Memory.LocalStack.CreateStringBounded(FrameTimeBytes);
        _ = time.AppendFormat("{0:HH:mm:ss}"u8, frame.Time);
        var size = Memory.LocalStack.CreateStringBounded(SizeBytes);
        _ = size.AppendFormat("{0} × {1}"u8, frame.Picture.Width, frame.Picture.Height);
        var options = new StudioUiPictureFrameOptions
        {
            State = StudioUiPictureState.Captured,
            StateNote = time,
            Facts = size
        };
        StudioUi.CapturedFrame(
            frame.GameName,
            frame.Picture,
            FramePictureHeight,
            options);
        size.Destroy();
        time.Destroy();
    }

    private static void ShowComposer(ref Chat chat)
    {
        var fieldOptions = new StudioUiTextFieldOptions
        {
            Placeholder = "Ask Claude"u8,
            RowCount = 2
        };
        var key = StudioUi.CommandField(
            "##Message"u8,
            ref chat.Draft,
            fieldOptions);
        var newChatOptions = new StudioUiButtonOptions
        {
            Kind = StudioUiButtonKind.Ghost,
            IsDisabled = chat.Messages.IsEmpty
        };
        chat.IsNewChatAsked |= StudioUi.Button("New chat"u8, newChatOptions);
        StudioUi.SameLine();
        if (ChatFunctions.HasRoom(chat))
        {
            StudioUi.Text(chat.Program.IsAlive ? "Send the next message when Claude is done"u8 : "Ctrl+Enter sends"u8, MutedText);
        }
        else
        {
            var fullOptions = new StudioUiTextOptions
            {
                Color = StudioUiTextColor.Error,
                Icon = UiIcon.Error
            };
            StudioUi.Text("This chat is full. Start a new one."u8, fullOptions);
        }

        StudioUi.SameLine();
        var sendOptions = new StudioUiButtonOptions
        {
            Kind = StudioUiButtonKind.Primary,
            Icon = UiIcon.Send,
            IsDisabled = !ChatFunctions.CanSend(chat),
            IsTrailing = true
        };
        var isSent = StudioUi.Button("Send"u8, sendOptions);
        if (isSent || key == StudioUiCommandKey.Enter)
        {
            ChatFunctions.Send(ref chat, ClaudeCode.ProgramName);
        }

        StudioUi.TextWrapped("AI assistant. Claude can be wrong."u8, MutedText);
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
