// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Studio.Tests;

internal sealed class FakeGame : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("fake game-");

    public FakeGame(
        string assetyard,
        string cook,
        string build,
        string play)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        Project = Encoding.UTF8.GetBytes(Path.Combine(_folder.FullName, "Games.Fake.csproj"));
        BuildAssetyardCommand = WriteScript("assetyard", assetyard);
        CookCommand = WriteScript("cook", cook);
        BuildCommand = WriteScript("build", build + $"\necho '{Path.Combine(_folder.FullName, "play")}'\n");
        _ = WriteScript("play", play);
    }

    public byte[] Project { get; }

    public byte[] BuildAssetyardCommand { get; }

    public byte[] CookCommand { get; }

    public byte[] BuildCommand { get; }

    public string FolderPath => _folder.FullName;

    public string[] GetArguments(string step)
    {
        return System.IO.File.ReadAllLines(Path.Combine(_folder.FullName, step + ".arguments"));
    }

    public bool HasStarted(string step)
    {
        return HasFile(step + ".arguments");
    }

    public bool HasFile(string name)
    {
        return System.IO.File.Exists(Path.Combine(_folder.FullName, name));
    }

    public void Dispose()
    {
        _folder.Delete(true);
    }

    private byte[] WriteScript(string step, string script)
    {
        var path = Path.Combine(_folder.FullName, step);
        var start = $"#!/bin/sh\ncd '{_folder.FullName}'\nprintf '%s\\n' \"$@\" > {step}.new\nmv {step}.new {step}.arguments\n";
        System.IO.File.WriteAllText(path, start + script);
        if (!OperatingSystem.IsWindows())
        {
            System.IO.File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        return Encoding.UTF8.GetBytes(path + "\n");
    }
}
