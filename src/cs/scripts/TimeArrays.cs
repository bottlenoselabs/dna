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
const string CommitAfter = "9250a0b615d49fa0102531e348dd5ee6058b3f7b";
const string Benchmark = "src/cs/benchmarks/Storage";
const string Framework = "src/cs/production/framework/Dna.Framework";
const string Assetyard = "src/cs/production/tools/Assetyard";
const int DefaultLayoutCount = 5;
const int RoundsOfALayout = 2;
const int RoundsOfAGame = 5;
const int MostPaddingLines = 240;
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
var layoutCount = args.Select(argument => int.TryParse(argument, CultureInfo.InvariantCulture, out var count) ? count : 0).Append(0).Max();
layoutCount = layoutCount == 0 ? DefaultLayoutCount : layoutCount;
var hasArrays = !args.Contains("games");
var hasGames = !args.Contains("arrays");
var root = Path.GetFullPath(Path.Combine((string)AppContext.GetData("EntryPointFileDirectoryPath")!, "..", "..", ".."));
var temp = Directory.CreateTempSubdirectory("dna-").FullName;
temp = OperatingSystem.IsMacOS() && temp.StartsWith("/var/", StringComparison.Ordinal) ? "/private" + temp : temp;
var before = Path.Combine(temp, "main");
var after = Path.Combine(temp, "392");
var programs = Directory.CreateDirectory(Path.Combine(temp, "programs")).FullName;
var extension = OperatingSystem.IsWindows() ? ".exe" : string.Empty;
(string Tree, bool HasChecks)[] builds = [("main", true), ("392", true), ("main", false), ("392", false)];
var times = new Dictionary<(string Program, string Case, int Layout), double>();
var report = new StringBuilder();
var resultPath = Path.Combine(root, "artifacts", "array-timings.md");

Write($"{Computer.ReadName()}. Layouts of the code: {layoutCount}.");
Console.WriteLine($"The logs are in {temp}");
try
{
    if (!AddTree(before, CommitBefore) || !AddTree(after, CommitAfter))
    {
        return 1;
    }

    if (hasArrays)
    {
        CopyCases(before, false);
        CopyCases(after, true);
        for (var layout = 1; layout <= layoutCount; layout++)
        {
            WritePadding(before, layout);
            WritePadding(after, layout);
            if (!BuildArrays(layout))
            {
                return 1;
            }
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
    foreach (var tree in new[] { before, after }.Where(Directory.Exists))
    {
        _ = Run(root, "git-worktree-remove", "git", ["worktree", "remove", "--force", tree]);
    }
}

bool AddTree(string tree, string commit)
{
    return Run(root, "git-worktree", "git", ["worktree", "add", "--quiet", "--detach", tree, commit]);
}

void CopyCases(string tree, bool hasNew)
{
    var folder = Path.Combine(root, Benchmark);
    var files = Directory.GetFiles(folder, "Trial*.cs").Where(path => hasNew || !Path.GetFileName(path).Contains("New", StringComparison.Ordinal));
    foreach (var path in files.Append(Path.Combine(folder, "Program.cs")))
    {
        File.Copy(path, Path.Combine(tree, Benchmark, Path.GetFileName(path)), true);
    }
}

void WritePadding(string tree, int layout)
{
    var random = new Random(layout);
    var benchmark = Path.Combine(tree, Benchmark);
    var names = Directory.GetFiles(benchmark, "*.cs")
        .Select(path => Path.GetFileNameWithoutExtension(path))
        .Where(name => !name.Contains('.', StringComparison.Ordinal) && !name.EndsWith("Padding", StringComparison.Ordinal) && !name.Contains("New", StringComparison.Ordinal))
        .Order(StringComparer.Ordinal)
        .Prepend("A0")
        .ToArray();
    var calls = new StringBuilder("        sum = FirstPadding.Fill(sum);\n");
    WritePaddingFile(Path.Combine(tree, Framework, "A0Padding.cs"), "bottlenoselabs.Dna.Framework", "public static class FirstPadding", random);
    foreach (var name in names)
    {
        WritePaddingFile(Path.Combine(benchmark, name + "Padding.cs"), "bottlenoselabs.Dna.Benchmarks.Storage", $"internal static class {name}Padding", random);
        _ = calls.Append(CultureInfo.InvariantCulture, $"        sum = {name}Padding.Fill(sum);\n");
    }

    File.WriteAllText(Path.Combine(benchmark, "TrialPadding.Layout.cs"), $$"""
        namespace bottlenoselabs.Dna.Benchmarks.Storage;

        internal static partial class TrialPadding
        {
            static partial void FillAll(ref ulong sum)
            {
        {{calls}}    }
        }

        """);
}

void WritePaddingFile(
    string path,
    string folderNamespace,
    string type,
    Random random)
{
    var lines = new StringBuilder();
    for (var i = random.Next(1, MostPaddingLines); i > 0; i--)
    {
        _ = lines.Append(CultureInfo.InvariantCulture, $"        value = (value * {random.Next(3, 60_000)}) ^ (value >> {random.Next(1, 60)});\n");
    }

    File.WriteAllText(path, $$"""
        using System.Runtime.CompilerServices;

        namespace {{folderNamespace}};

        {{type}}
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            public static ulong Fill(ulong value)
            {
        {{lines}}        return value;
            }
        }

        """);
}

bool BuildArrays(int layout)
{
    foreach (var hasChecks in new[] { true, false })
    {
        if (!BuildInBoth((folder, tree) => BuildArraysIn(folder, GetProgramName(tree, hasChecks), layout, hasChecks)))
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
    var isBranchBuilt = build(after, "392");
    mainBuild.Join();
    return isMainBuilt && isBranchBuilt;
}

bool BuildArraysIn(
    string folder,
    string program,
    int layout,
    bool hasChecks)
{
    var name = $"{program}-{layout}";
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
    File.Delete(Path.Combine(folder, Framework, "A0Padding.cs"));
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
    for (var round = 0; round < layoutCount * RoundsOfALayout; round++)
    {
        var layout = (round % layoutCount) + 1;
        Rest($"Round {round + 1} of the arrays, with layout {layout}");
        for (var number = 0; number < cases.Length; number++)
        {
            foreach (var (tree, hasChecks) in round % 2 == 0 ? builds : builds.Reverse())
            {
                if (number < FirstNewCase || tree != "main")
                {
                    TimeCase(GetProgramName(tree, hasChecks), number, layout);
                }
            }
        }
    }
}

void TimeCase(
    string program,
    int number,
    int layout)
{
    var name = cases[number].Name;
    var output = Start(Path.Combine(programs, $"{program}-{layout}{extension}"), [number.ToString(CultureInfo.InvariantCulture)], out _);
    var match = Regex.Match(output, $@"info: {Regex.Escape(name)}: ([\d.]+) ns");
    var time = match.Success ? double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : double.NaN;
    var best = times.GetValueOrDefault((program, name, layout), double.MaxValue);
    times[(program, name, layout)] = Math.Min(best, time);
}

void TimeGames()
{
    Thread.Sleep(TimeSpan.FromSeconds(SecondsAfterBuilding));
    for (var round = 1; round <= RoundsOfAGame; round++)
    {
        Rest($"Round {round} of the games");
        foreach (var (game, recording) in games)
        {
            string[] trees = round % 2 == 0 ? ["392", "main"] : ["main", "392"];
            foreach (var tree in trees)
            {
                var program = GetBuiltProgram(tree == "main" ? before : after, "Games." + game);
                _ = Start(program, ["--no-window", "--replay-input", Path.Combine(root, Benchmark, "Recordings", recording)], out var seconds);
                times[(tree, game, round)] = seconds;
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
    var heat = Computer.ReadHeat();
    for (var i = 0; i < MostRests && heat.IsSlowed == true; i++)
    {
        Thread.Sleep(TimeSpan.FromSeconds(SecondsBetweenRests));
        heat = Computer.ReadHeat();
    }

    Console.WriteLine($"{what}: {Computer.ReadLoad()}, {heat.Text}");
}

void WriteArrays()
{
    Write("\nEach is the middle of the layouts, and the lowest and the highest. A difference that's smaller than those ranges isn't one.");
    Write("\n| Nanoseconds, or as it says | `main` | #392 | `main`, no checks | #392, no checks |\n|---|---|---|---|---|");
    foreach (var (name, text) in cases)
    {
        Write($"| {text} | {string.Join(" | ", builds.Select(build => Format(GetProgramName(build.Tree, build.HasChecks), name)))} |");
    }
}

void WriteGames()
{
    Write($"\nEach is the middle of {RoundsOfAGame} runs, and the shortest and the longest.");
    Write("\n| Seconds to replay | `main` | #392 |\n|---|---|---|");
    foreach (var (game, _) in games)
    {
        Write($"| {game} | {Format("main", game)} | {Format("392", game)} |");
    }
}

string Format(string program, string name)
{
    var sorted = times.Where(time => time.Key.Program == program && time.Key.Case == name).Select(time => time.Value).Order().ToArray();
    if (sorted.Length == 0)
    {
        return "–";
    }

    if (sorted.Any(double.IsNaN))
    {
        return "failed";
    }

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
