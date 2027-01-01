// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class RunLogFunctions
{
    private const int MostBytesAtOnce = 4 * 1024;
    private const int TimeAndLevelBytes = 32;
    private const int MostFiles = 4;
    private const int MostPathBytes = 32;

    public static void Start(ref RunLog log, ref Diagnostics diagnostics)
    {
        DiagnosticsFunctions.Clear(ref diagnostics);
        Reset(ref log);
        for (var number = 1; number <= MostFiles; number++)
        {
            if (TryOpen(ref log, number))
            {
                return;
            }
        }

        DiagnosticsFunctions.AddLine(
            ref diagnostics,
            "DNA Studio: warning: The file for the game's messages couldn't be made, so they're only in the terminal that DNA Studio was started from."u8,
            default);
    }

    public static void Open(ref RunLog log, StringSpan fileName)
    {
        Reset(ref log);
        _ = TryOpenFile(ref log, fileName);
    }

    private static void Reset(ref RunLog log)
    {
        log.Writer.Close();
        log.Reader.Close();
        _ = log.Lines.TakeRest();
        log.ReadBytes = 0;
        log.Writer = default;
        log.Reader = default;
    }

    public static void AddOutput(in RunLog log, StringSpan line)
    {
        if (!log.Writer.IsOpen)
        {
            Log.Info("{0}"u8, line);
            return;
        }

        var text = Memory.LocalStack.CreateStringBounded(line.Length + TimeAndLevelBytes);
        _ = text.AppendFormat("{0:HH:mm:ss.fff} info: {1}\n"u8, LocalTime.Now, line);
        _ = log.Writer.Write(text.AsUtf8());
        text.Destroy();
    }

    public static void Read(
        ref RunLog log,
        ref Diagnostics diagnostics,
        StringSpan gameFolder)
    {
        if (!log.Reader.IsOpen)
        {
            return;
        }

        var size = log.Reader.GetSize();
        while (!size.IsError && log.ReadBytes < size.Value)
        {
            var free = log.Lines.GetFree();
            free = free[..Math.Min(free.Length, MostBytesAtOnce)];
            var read = log.Reader.Read(free, log.ReadBytes);
            if (read.IsError || read.Value == 0)
            {
                return;
            }

            var length = read.Value == free.Length ? GetWholeLinesLength(free) : read.Value;
            ParentProgram.WriteErrors(free[..length]);
            log.Lines.Advance(length);
            log.ReadBytes += length;
            while (log.Lines.TryTakeLine(out var line))
            {
                DiagnosticsFunctions.AddLine(
                    ref diagnostics,
                    line,
                    gameFolder);
            }
        }
    }

    public static void ReadLastLine(
        ref RunLog log,
        ref Diagnostics diagnostics,
        StringSpan gameFolder)
    {
        DiagnosticsFunctions.AddLine(
            ref diagnostics,
            log.Lines.TakeRest(),
            gameFolder);
    }

    private static bool TryOpen(ref RunLog log, int number)
    {
        var path = Memory.LocalStack.CreateStringBounded(MostPathBytes);
        _ = path.AppendFormat("run-{0}.txt"u8, number);
        var isOpen = TryOpenFile(ref log, path);
        path.Destroy();
        return isOpen;
    }

    private static bool TryOpenFile(ref RunLog log, StringSpan path)
    {
        if (!Files.Replace(FileFolder.PlayerData, path, default).IsError)
        {
            log.Writer = Files.Create(FileFolder.PlayerData, path);
            log.Reader = Files.Open(FileFolder.PlayerData, path);
        }

        if (log.Writer.IsOpen && log.Reader.IsOpen)
        {
            return true;
        }

        log.Writer.Close();
        log.Reader.Close();
        log.Writer = default;
        log.Reader = default;
        return false;
    }

    private static int GetWholeLinesLength(ReadOnlySpan<byte> bytes)
    {
        var length = bytes.LastIndexOf((byte)'\n') + 1;
        return length == 0 ? bytes.Length : length;
    }
}
