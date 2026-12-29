// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

internal sealed class GameBuilds
{
    private const string Assetyard = "src/cs/production/tools/Assetyard";
    private const string Recordings = "src/cs/production/tools/Recordings/Recordings.cs";
    private const int MostLinesOfAFailure = 30;

    private readonly string _game;
    private readonly string _name;
    private readonly string _root;
    private readonly string _mainFolder;

    public GameBuilds(string game, string root)
    {
        TempFolder = GetRealPath(Directory.CreateTempSubdirectory("dna-").FullName);
        _root = root;
        _game = Path.Combine("src/cs", game);
        _name = Path.GetFileNameWithoutExtension(Directory.GetFiles(Path.Combine(root, _game), "*.csproj").Single());
        _mainFolder = Path.Combine(TempFolder, "main");
    }

    public string TempFolder { get; }

    public string Branch => GetProgram(_root);

    public string Main => GetProgram(_mainFolder);

    public static string FindRoot()
    {
        var scriptFolder = (string)AppContext.GetData("EntryPointFileDirectoryPath")!;
        return Path.GetFullPath(Path.Combine(scriptFolder, "..", "..", ".."));
    }

    public bool ConvertToText(string recording, string textRecording)
    {
        return Run(_root, "convert-recording", "dotnet", [Recordings, recording, textRecording]);
    }

    public bool BuildBranch()
    {
        return Build(_root, "branch");
    }

    public bool BuildBranchAndMain()
    {
        if (!Run(_root, "git-fetch", "git", ["fetch", "--quiet", "origin", "main"])
            || !Run(_root, "git-merge-base", "git", ["merge-base", "HEAD", "origin/main"]))
        {
            return false;
        }

        var commit = File.ReadAllText(GetLogPath("git-merge-base")).Trim();
        if (!Run(_root, "git-worktree", "git", ["worktree", "add", "--quiet", "--detach", _mainFolder, commit]))
        {
            return false;
        }

        var isMainBuilt = false;
        var mainBuild = new Thread(() => isMainBuilt = Build(_mainFolder, "main"));
        mainBuild.Start();
        var isBranchBuilt = BuildBranch();
        mainBuild.Join();
        return isMainBuilt && isBranchBuilt;
    }

    public void RemoveMain()
    {
        if (Directory.Exists(_mainFolder))
        {
            _ = Run(_root, "git-worktree-remove", "git", ["worktree", "remove", _mainFolder]);
        }
    }

    public string GetLogPath(string name)
    {
        return Path.Combine(TempFolder, name + ".log");
    }

    public int Start(
        string folder,
        string logName,
        string program,
        IEnumerable<string> arguments,
        bool isGitHidden = false)
    {
        using var log = File.OpenHandle(GetLogPath(logName), FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
        var startInfo = new ProcessStartInfo(program, arguments)
        {
            WorkingDirectory = folder,
            StandardOutputHandle = log,
            StandardErrorHandle = log
        };
        if (isGitHidden)
        {
            startInfo.Environment["GIT_DIR"] = Path.Combine(TempFolder, "no-git");
        }

        using var process = Process.Start(startInfo)!;
        process.WaitForExit();
        return process.ExitCode;
    }

    private static string GetRealPath(string folder)
    {
        return OperatingSystem.IsMacOS() && folder.StartsWith("/var/", StringComparison.Ordinal) ? "/private" + folder : folder;
    }

    private bool Build(string folder, string name)
    {
        string[] cook = ["run", "--project", Assetyard, "--", "cook", _game];
        var gpuApi = Environment.GetEnvironmentVariable("GpuApi");
        if (!string.IsNullOrEmpty(gpuApi))
        {
            cook = [.. cook, "--gpu-api", gpuApi];
        }

        return Run(folder, $"cook-{name}", "dotnet", cook)
            && Run(folder, $"build-{name}", "dotnet", ["build", _game, "-c", "Release", "-p:IsZeroCSharp=true"], true);
    }

    private bool Run(
        string folder,
        string logName,
        string program,
        IEnumerable<string> arguments,
        bool isGitHidden = false)
    {
        if (Start(folder, logName, program, arguments, isGitHidden) == 0)
        {
            return true;
        }

        var lastLines = File.ReadLines(GetLogPath(logName)).TakeLast(MostLinesOfAFailure);
        Console.Error.WriteLine($"FAILED  {logName}{Environment.NewLine}{string.Join(Environment.NewLine, lastLines)}");
        return false;
    }

    private string GetProgram(string folder)
    {
        var gpuApiFolder = Environment.GetEnvironmentVariable("GpuApi") switch
        {
            "None" => "none",
            "Vulkan" when OperatingSystem.IsMacOS() => "vulkan",
            _ => string.Empty
        };
        return Path.Combine(folder, "artifacts", "zero-cs", gpuApiFolder, "bin", _name, "release", OperatingSystem.IsWindows() ? _name + ".exe" : _name);
    }
}
