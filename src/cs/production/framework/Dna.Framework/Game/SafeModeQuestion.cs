// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class SafeModeQuestion
{
    public const int MaximumTextLength = 2048;

    private const int CrashedExitCode = 1;
    private const int WaitMilliseconds = 1000;

    private static StringInline _title;
    private static bool _isAsking;
    private static bool _isSafeMode;
    private static ulong _askingThreadId;

    private static ReadOnlySpan<byte> StoppedHeading => "{0} stopped because of a problem"u8;

    public static delegate*<void> AfterCrash
    {
        get
        {
            unsafe
            {
                return &AskAfterCrash;
            }
        }
    }

    public static void Prepare(
        ReadOnlySpan<byte> title,
        bool isAsking,
        bool isSafeMode)
    {
        _title = CutTitle(title);
        _isAsking = isAsking && App.HasMessageBox;
        _isSafeMode = isSafeMode;
        App.AfterCrash = AfterCrash;
    }

    public static void Forget()
    {
        _isAsking = false;
    }

    public static bool IsPlayedByAPerson(
        scoped in GameOptions options,
        scoped in GameCommandLine commandLine,
        bool hasWindow,
        bool hasRawAssets)
    {
        var isRepeated = commandLine.HasFrameCount || !commandLine.RecordInput.IsEmpty || !commandLine.ReplayInput.IsEmpty;
        var automation = options.Automation;
        var isAutomated = automation.FrameCount > 0 || !automation.RecordInput.IsEmpty || !automation.ReplayInput.IsEmpty;
        return hasWindow && !hasRawAssets && !isRepeated && !isAutomated;
    }

    public static StringInline CutTitle(ReadOnlySpan<byte> title)
    {
        Span<byte> cut = stackalloc byte[StringInline.MaximumLength];
        var length = Utf8.Write(title, cut, out _);
        return new StringInline(cut[..length]);
    }

    public static void AskAfterFailedRun()
    {
        if (_isAsking)
        {
            Ask(StoppedHeading);
        }
    }

    public static void AskAfterFailedStart()
    {
        if (_isAsking)
        {
            Ask("{0} couldn't start"u8);
        }
    }

    public static int WriteText(
        Span<byte> destination,
        ReadOnlySpan<byte> title,
        ReadOnlySpan<byte> logFolder,
        bool isSafeMode)
    {
        var length = 0;
        if (!logFolder.IsEmpty)
        {
            length = Strings.Format(
                destination,
                "The newest log in this folder says why:\n{0}"u8,
                1,
                logFolder,
                default,
                default,
                default,
                out _);
        }

        if (isSafeMode)
        {
            return length;
        }

        length += Strings.Format(
            destination[length..],
            "{0}Do you want to start {1} in safe mode? It uses the default settings, and yours are kept unless you change them there."u8,
            2,
            length == 0 ? default : "\n\n"u8,
            title,
            default,
            default,
            out _);
        return length;
    }

    private static void AskAfterCrash()
    {
        if (!_isAsking)
        {
            return;
        }

        var threadId = Thread.CurrentId;
        var askingThreadId = Interlocked.CompareExchange(ref _askingThreadId, threadId, 0);
        if (askingThreadId == threadId)
        {
            return;
        }

        while (askingThreadId != 0)
        {
            Thread.Sleep(WaitMilliseconds);
        }

        Ask(StoppedHeading);
        App.EndAtOnce(CrashedExitCode);
    }

    private static void Ask(ReadOnlySpan<byte> headingTemplate)
    {
        var title = _title;
        Span<byte> heading = stackalloc byte[StringInline.MaximumLength + 64];
        var headingLength = Strings.Format(
            heading,
            headingTemplate,
            1,
            title,
            default,
            default,
            default,
            out _);
        Span<byte> folder = stackalloc byte[Files.MaximumPathLength];
        var folderLength = Log.HasFile ? LogFiles.WriteFolder(folder) : 0;
        Span<byte> text = stackalloc byte[MaximumTextLength];
        var textLength = WriteText(
            text,
            title.AsUtf8(),
            folder[..folderLength],
            _isSafeMode);
        if (App.ShowMessageBox(heading[..headingLength], text[..textLength], !_isSafeMode))
        {
            StartInSafeMode();
        }
    }

    private static void StartInSafeMode()
    {
        Span<byte> path = stackalloc byte[Files.MaximumPathLength];
        var length = Files.ReadExecutablePath(path);
        if (length <= 0 || !App.StartProgram(path[..length], GameCommandLine.SafeMode))
        {
            Log.Error("The game couldn't be started again in safe mode."u8);
        }
    }
}
