// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace bottlenoselabs.Dna.Studio.Tests;

internal sealed class FakeClaude : IDisposable
{
    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("fake claude-");

    public FakeClaude(string script)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        ProgramPath = Encoding.UTF8.GetBytes(Path.Combine(_folder.FullName, "claude"));
        var start = $"#!/bin/sh\ncd '{_folder.FullName}' || exit\ncat > question\nprintf '%s\\n' \"$@\" > arguments\n";
        System.IO.File.WriteAllText(Path.Combine(_folder.FullName, "claude"), start + script);
        if (!OperatingSystem.IsWindows())
        {
            System.IO.File.SetUnixFileMode(Path.Combine(_folder.FullName, "claude"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    public byte[] ProgramPath { get; }

    public bool HasFolder => Directory.Exists(_folder.FullName);

    public string Question => System.IO.File.ReadAllText(Path.Combine(_folder.FullName, "question"));

    public string ChatQuestion => ReadChatContent().Last().GetProperty("text").GetString()!;

    public byte[] ChatPicture
    {
        get
        {
            var picture = ReadChatContent().First();
            return picture.GetProperty("type").GetString() == "image" ? picture.GetProperty("source").GetProperty("data").GetBytesFromBase64() : [];
        }
    }

    public string[] Arguments => System.IO.File.ReadAllLines(Path.Combine(_folder.FullName, "arguments"));

    public static string Say(string text)
    {
        return "echo '{\"type\":\"stream_event\",\"event\":{\"delta\":{\"text\":\"" + text + "\"}},\"session_id\":\"0128a83a\"}'\n";
    }

    public static string End()
    {
        return "echo '{\"is_error\":false,\"type\":\"result\",\"session_id\":\"0128a83a\"}'\n";
    }

    public bool HasFile(string name)
    {
        return System.IO.File.Exists(Path.Combine(_folder.FullName, name));
    }

    public void WaitForFile(string name)
    {
        var start = Stopwatch.GetTimestamp();
        while (!HasFile(name))
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
        }
    }

    public void EndProgramIn(string name)
    {
        var id = System.IO.File.ReadAllText(Path.Combine(_folder.FullName, name)).Trim();
        using var program = Process.GetProcessById(int.Parse(id, CultureInfo.InvariantCulture));
        program.Kill();
    }

    public void Dispose()
    {
        var start = Stopwatch.GetTimestamp();
        while (HasFolder)
        {
            try
            {
                _folder.Delete(true);
            }
            catch (IOException) when (Stopwatch.GetElapsedTime(start) < MostTime)
            {
                System.Threading.Thread.Sleep(1);
            }
        }
    }

    private JsonElement[] ReadChatContent()
    {
        var message = JsonElement.Parse(Question).GetProperty("message");
        return [.. message.GetProperty("content").EnumerateArray()];
    }
}
