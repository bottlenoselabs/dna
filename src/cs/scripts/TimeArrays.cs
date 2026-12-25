#!/usr/bin/env dotnet
#:include Computer.cs
#:include Computer.Linux.cs
#:include Computer.MacOS.cs
#:include Computer.Windows.cs
#:include Heat.cs
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

const string CommitBefore = "ecfed16b1320e9f05e028bd287576b9792cd0d18";
const string Benchmark = "src/cs/benchmarks/Storage";
const string Assetyard = "src/cs/production/tools/Assetyard";
const int DefaultRoundCount = 5;
const int FirstNewCase = 18;
const int SecondsAfterBuilding = 30;
const int SecondsBetweenRests = 10;
const int MostRests = 30;
const int MostLinesOfAFailure = 30;

(string Name, string Text)[] cases =
[
    ("pause-add", "The longest `Add` while an array grows to 1,000,000 items"),
    ("add-grow", "`Add` while it grows to 1,000,000 items"),
    ("small-room", "`Add` with room, 1,000 items"),
    ("add-room", "`Add` with room, 1,000,000 items, once"),
    ("room-x10", "`Add` with room, 1,000,000 items, ten times"),
    ("make-16", "Make an array, add 16 items and destroy it"),
    ("small-index", "Read by index, 1,000 items"),
    ("small-span", "Read by span, 1,000 items"),
    ("look-1000000", "Read a new array of 1,000,000 items in a random order, once"),
    ("look-1000000x10", "The same, ten times"),
    ("get-10000", "Get a component of one of 10,000 entities"),
    ("get-100000x10", "Get a component of one of 100,000 entities"),
    ("e-make", "Make an entity"),
    ("e-destroy", "Destroy an entity"),
    ("e-replace", "Replace an entity, one of 100,000"),
    ("e-tag", "Add and remove a tag"),
    ("e-loop", "Loop over entities"),
    ("pause-make", "The longest pause while making 100,000 entities"),
    ("adder-1000", "Add with an adder, 1,000 items"),
    ("adder-1000000", "Add with an adder, 1,000,000 items"),
    ("many-1000", "`AddMany`, 1,000 items"),
    ("many-1000000", "`AddMany`, 1,000,000 items"),
    ("shared-16", "Make an array on a shared stack, add 16 items and destroy it"),
    ("shared-adder-16", "The same with an adder"),
    ("far-room", "`Add` with room, above an array of 400 KB, 1,000 items"),
    ("far-index", "Read by index there"),
    ("living-look", "Read a new array of 1,000,000 items in a random order, on a stack that's kept"),
    ("living-room", "`Add` with room there, 1,000,000 items")
];
(string Name, string Recording)[] games =
[
    ("ArenaOS", "arenaos-storm.txt"),
    ("PlanetOS", "planetos-256x.txt")
];

Console.OutputEncoding = Encoding.UTF8;
var roundCount = args.Select(argument => int.TryParse(argument, CultureInfo.InvariantCulture, out var count) ? count : 0).Append(0).Max();
roundCount = roundCount == 0 ? DefaultRoundCount : roundCount;
var hasArrays = !args.Contains("games");
var hasGames = !args.Contains("arrays");
var root = Path.GetFullPath(Path.Combine((string)AppContext.GetData("EntryPointFileDirectoryPath")!, "..", "..", ".."));
var temp = Directory.CreateTempSubdirectory("dna-arrays-").FullName;
temp = OperatingSystem.IsMacOS() && temp.StartsWith("/var/", StringComparison.Ordinal) ? "/private" + temp : temp;
var before = Path.Combine(temp, "main");
var programs = Directory.CreateDirectory(Path.Combine(temp, "programs")).FullName;
var extension = OperatingSystem.IsWindows() ? ".exe" : string.Empty;
(string Tree, string Folder, bool HasChecks)[] builds = [("main", before, true), ("392", root, true), ("main", before, false), ("392", root, false)];
var times = new Dictionary<(string Program, string Case), List<double>>();
var report = new StringBuilder();
var resultPath = Path.Combine(root, "artifacts", "array-timings.md");

Write($"{Computer.ReadName()}, rounds: {roundCount}. Each is the middle of the rounds, and the lowest and the highest.");
Console.WriteLine($"The logs are in {temp}");
try
{
    if (!Run(root, "git-worktree", "git", ["worktree", "add", "--quiet", "--detach", before, CommitBefore]))
    {
        return 1;
    }

    if (hasArrays)
    {
        CopyCases();
        if (!BuildArrays())
        {
            return 1;
        }

        TimeArrays();
        WriteArrays();
    }

    if (hasGames)
    {
        if (!BuildInBoth(BuildGames))
        {
            return 1;
        }

        TimeGames();
        WriteGames();
    }

    Console.WriteLine($"\nThis is in {resultPath} too.");
    return 0;
}
finally
{
    if (Directory.Exists(before))
    {
        _ = Run(root, "git-worktree-remove", "git", ["worktree", "remove", "--force", before]);
    }
}

void CopyCases()
{
    var folder = Path.Combine(root, Benchmark);
    var files = Directory.GetFiles(folder, "Trial*.cs").Where(path => !Path.GetFileName(path).Contains("New", StringComparison.Ordinal));
    foreach (var path in files.Append(Path.Combine(folder, "Program.cs")))
    {
        File.Copy(path, Path.Combine(before, Benchmark, Path.GetFileName(path)), true);
    }
}

bool BuildArrays()
{
    foreach (var hasChecks in new[] { true, false })
    {
        if (!BuildInBoth((folder, tree) => BuildArraysIn(folder, tree, hasChecks)))
        {
            return false;
        }
    }

    return true;
}

bool BuildInBoth(Func<string, string, bool> build)
{
    var isMainBuilt = false;
    var mainBuild = new Thread(() => isMainBuilt = build(before, "main"));
    mainBuild.Start();
    var isBranchBuilt = build(root, "392");
    mainBuild.Join();
    return isMainBuilt && isBranchBuilt;
}

bool BuildArraysIn(
    string folder,
    string tree,
    bool hasChecks)
{
    var name = GetProgramName(tree, hasChecks);
    string[] options = ["-c", "Release", "-p:IsZeroCSharp=true", "-p:GpuApi=None", $"-p:IsEnabledChecks={(hasChecks ? "true" : "false")}"];
    if (!Run(folder, $"build-{name}", "dotnet", ["build", Benchmark, .. options]))
    {
        return false;
    }

    File.Copy(GetBuiltProgram(folder, "Benchmarks.Storage"), Path.Combine(programs, name + extension));
    return true;
}

bool BuildGames(string folder, string tree)
{
    if (!Run(folder, $"cook-{tree}", "dotnet", ["run", "--project", Assetyard, "--configuration", "Release", "--", "cook", "src/cs", "--gpu-api", "None"]))
    {
        return false;
    }

    foreach (var (game, _) in games)
    {
        if (!Run(folder, $"build-{tree}-{game}", "dotnet", ["build", $"src/cs/games/{game}", "-c", "Release", "-p:IsZeroCSharp=true", "-p:GpuApi=None"]))
        {
            return false;
        }
    }

    return true;
}

void TimeArrays()
{
    Thread.Sleep(TimeSpan.FromSeconds(SecondsAfterBuilding));
    for (var round = 1; round <= roundCount; round++)
    {
        Rest($"Round {round} of the arrays");
        for (var number = 0; number < cases.Length; number++)
        {
            foreach (var (tree, _, hasChecks) in round % 2 == 0 ? builds.Reverse() : builds)
            {
                if (number < FirstNewCase || tree != "main")
                {
                    var program = GetProgramName(tree, hasChecks);
                    var output = Start(Path.Combine(programs, program + extension), [number.ToString(CultureInfo.InvariantCulture)], out _);
                    var match = Regex.Match(output, $@"info: {Regex.Escape(cases[number].Name)}: ([\d.]+) ns");
                    Add(program, cases[number].Name, match.Success ? double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : double.NaN);
                }
            }
        }
    }
}

void TimeGames()
{
    Thread.Sleep(TimeSpan.FromSeconds(SecondsAfterBuilding));
    for (var round = 1; round <= roundCount; round++)
    {
        Rest($"Round {round} of the games");
        foreach (var (game, recording) in games)
        {
            string[] trees = round % 2 == 0 ? ["392", "main"] : ["main", "392"];
            foreach (var tree in trees)
            {
                var program = GetBuiltProgram(tree == "main" ? before : root, "Games." + game);
                _ = Start(program, ["--no-window", "--replay-input", Path.Combine(root, Benchmark, "Recordings", recording)], out var seconds);
                Add(tree, game, seconds);
            }
        }
    }
}

string Start(
    string program,
    string[] arguments,
    out double seconds)
{
    var command = OperatingSystem.IsMacOS() ? ["taskpolicy", "-a", program, .. arguments] : (string[])[program, .. arguments];
    var startInfo = new ProcessStartInfo(command[0], command[1..])
    {
        WorkingDirectory = Path.GetDirectoryName(program)!,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    var start = Stopwatch.GetTimestamp();
    using var process = Process.Start(startInfo)!;
    if (OperatingSystem.IsWindows() && !process.HasExited)
    {
        process.PriorityClass = ProcessPriorityClass.High;
    }

    var errors = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEnd() + errors.Result;
    process.WaitForExit();
    seconds = Stopwatch.GetElapsedTime(start).TotalSeconds;
    if (process.ExitCode != 0)
    {
        seconds = double.NaN;
        Console.Error.WriteLine($"FAILED  {program} {string.Join(' ', arguments)}: exit code {process.ExitCode}{Environment.NewLine}{output}");
    }

    return output;
}

void Rest(string what)
{
    for (var i = 0; i < MostRests; i++)
    {
        Thread.Sleep(TimeSpan.FromSeconds(SecondsBetweenRests));
        var heat = Computer.ReadHeat();
        if (heat.IsSlowed != true || i == MostRests - 1)
        {
            Console.WriteLine($"{what}: {Computer.ReadLoad()}, {heat.Text}");
            return;
        }
    }
}

void Add(
    string program,
    string name,
    double time)
{
    if (!times.TryGetValue((program, name), out var all))
    {
        all = times[(program, name)] = [];
    }

    all.Add(time);
}

void WriteArrays()
{
    Write("\n| Nanoseconds, or as it says | `main` | #392 | `main`, no checks | #392, no checks |\n|---|---|---|---|---|");
    foreach (var (name, text) in cases)
    {
        Write($"| {text} | {string.Join(" | ", builds.Select(build => Format(GetProgramName(build.Tree, build.HasChecks), name)))} |");
    }
}

void WriteGames()
{
    Write("\n| Seconds to replay | `main` | #392 |\n|---|---|---|");
    foreach (var (game, _) in games)
    {
        Write($"| {game} | {Format("main", game)} | {Format("392", game)} |");
    }
}

string Format(string program, string name)
{
    if (!times.TryGetValue((program, name), out var all))
    {
        return "–";
    }

    if (all.Any(double.IsNaN))
    {
        return "failed";
    }

    var sorted = all.Order().ToArray();
    var middle = sorted[sorted.Length / 2];
    var divisor = middle >= 1000 ? 1000 : 1;
    var unit = divisor == 1 ? string.Empty : " µs";
    return string.Create(CultureInfo.InvariantCulture, $"{middle / divisor:0.00}{unit} ({sorted[0] / divisor:0.00}–{sorted[^1] / divisor:0.00})");
}

void Write(string line)
{
    Console.WriteLine(line);
    _ = report.Append(line).Append('\n');
    _ = Directory.CreateDirectory(Path.GetDirectoryName(resultPath)!);
    File.WriteAllText(resultPath, report.ToString());
}

string GetProgramName(string tree, bool hasChecks)
{
    return hasChecks ? tree : tree + "-no-checks";
}

string GetBuiltProgram(string folder, string name)
{
    return Path.Combine(folder, "artifacts", "zero-cs", "bin", name, "release", name + extension);
}

bool Run(
    string folder,
    string logName,
    string program,
    IEnumerable<string> arguments)
{
    Console.WriteLine($"{logName}...");
    var logPath = Path.Combine(temp, logName + ".log");
    using (var log = File.OpenHandle(logPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
    {
        var startInfo = new ProcessStartInfo(program, arguments)
        {
            WorkingDirectory = folder,
            StandardOutputHandle = log,
            StandardErrorHandle = log
        };
        using var process = Process.Start(startInfo)!;
        process.WaitForExit();
        if (process.ExitCode == 0)
        {
            return true;
        }
    }

    Console.Error.WriteLine($"FAILED  {logName}{Environment.NewLine}{string.Join(Environment.NewLine, File.ReadLines(logPath).TakeLast(MostLinesOfAFailure))}");
    return false;
}
