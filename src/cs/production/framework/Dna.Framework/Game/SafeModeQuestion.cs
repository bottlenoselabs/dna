// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class SafeModeQuestion
{
    public const int MaximumTextLength = 2048;

    private const int MaximumHeadingLength = 256;
    private const int CrashedExitCode = 1;
    private const int WaitMilliseconds = 1000;

    private static bool _isAsking;
    private static bool _isSafeMode;
    private static int _isEnding;

    public static delegate*<void> AfterCrash
    {
        get
        {
            unsafe
            {
                return &AskAndEnd;
            }
        }
    }

    public static void Prepare(bool isAsking, bool isSafeMode)
    {
        _isAsking = isAsking && App.HasMessageBox;
        _isSafeMode = isSafeMode;
        App.AfterCrash = AfterCrash;
        if (_isAsking)
        {
            App.CatchCrashes();
        }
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

    public static void AskInANewProcess()
    {
        if (!_isAsking)
        {
            return;
        }

        Span<byte> path = stackalloc byte[Files.MaximumPathLength];
        var length = Files.ReadExecutablePath(path);
        var arguments = _isSafeMode ? "--dna-crashed\0--safe-mode\0"u8 : "--dna-crashed\0"u8;
        if (length <= 0 || !App.StartProgram(path[..length], arguments, false))
        {
            App.WriteLogFile("The question about safe mode couldn't be shown.\n"u8);
        }
    }

    public static bool TryAsk(scoped in GameOptions options)
    {
        if (!App.HasMessageBox)
        {
            return false;
        }

        Span<byte> arguments = stackalloc byte[App.MaximumArgumentsLength];
        var argumentsLength = Math.Max(App.ReadArguments(arguments), 0);
        if (GameCommandLine.Read(arguments[..argumentsLength], out var commandLine).IsError || !commandLine.IsCrashed)
        {
            return false;
        }

        _ = Files.SetGameId(options.Id);
        Ask(options.Title, commandLine.IsSafeMode);
        return true;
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

    private static void AskAndEnd()
    {
        if (!_isAsking)
        {
            return;
        }

        if (Interlocked.Exchange(ref _isEnding, 1) == 0)
        {
            AskInANewProcess();
        }
        else
        {
            Thread.Sleep(WaitMilliseconds);
        }

        App.EndAtOnce(CrashedExitCode);
    }

    private static void Ask(ReadOnlySpan<byte> title, bool isSafeMode)
    {
        Span<byte> heading = stackalloc byte[MaximumHeadingLength];
        var headingLength = Strings.Format(
            heading,
            "{0} stopped because of a problem"u8,
            1,
            title,
            default,
            default,
            default,
            out _);
        Span<byte> folder = stackalloc byte[Files.MaximumPathLength];
        var folderLength = LogFiles.WriteFolder(folder);
        Span<byte> text = stackalloc byte[MaximumTextLength];
        var textLength = WriteText(
            text,
            title,
            folder[..folderLength],
            isSafeMode);
        if (App.ShowMessageBox(heading[..headingLength], text[..textLength], !isSafeMode))
        {
            StartInSafeMode();
        }
    }

    private static void StartInSafeMode()
    {
        Span<byte> path = stackalloc byte[Files.MaximumPathLength];
        var length = Files.ReadExecutablePath(path);
        if (length <= 0 || !App.StartProgram(path[..length], "--safe-mode\0"u8, true))
        {
            Log.Error("The game couldn't be started again in safe mode."u8);
        }
    }
}
