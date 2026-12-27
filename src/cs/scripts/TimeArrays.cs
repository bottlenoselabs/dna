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

const string Benchmark = "src/cs/benchmarks/Storage";
const string Framework = "src/cs/production/framework/Dna.Framework";
const string Assetyard = "src/cs/production/tools/Assetyard";
const int DefaultLayoutCount = 5;
const int RoundsOfALayout = 2;
const int RoundsOfAGame = 5;
const int RoundsOfSlowMemory = 20;
const double SlowFactor = 1.5;
const int MostPaddingLines = 240;
const int SecondsAfterBuilding = 30;
const int SecondsBetweenRests = 10;
const int MostRests = 30;
const int MostLinesOfAFailure = 30;

(string Name, string Commit, string Title)[] versions =
[
    ("392", "717dcbe40243ceeb5ea884ef6df821517c54b320", "As it is"),
    ("hint", "a1495602d64e455aa5e0ad4f4115451293ab4952", "With the hint for 64 KB pages"),
    ("closer", "249a35ee66ca25b6df3063d79470de2a17cb4686", "Each array reserves 64 MB, not 2 GB")
];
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
    ("living-room", "`Add` with room there, 1,000,000 items"),
    ("thread-16", "Make an array on `Memory.Stack`, add 16 items and destroy it"),
    ("read-2", "Read the first item of a random one of 2 arrays"),
    ("add-32", "`Add` to a random one of 32 arrays"),
    ("read-32", "Read the first item of a random one of 32 arrays"),
    ("add-512", "`Add` to a random one of 512 arrays"),
    ("read-512", "Read the first item of a random one of 512 arrays"),
    ("add-32-of-512", "`Add` to a random one of 32 of the 512, each 16 after the one before"),
    ("read-32-of-512", "Read the first item of a random one of those 32"),
    ("step-6", "6 `ArrayBounded`s of 10,000 numbers in step, each number"),
    ("step-12", "12 `ArrayBounded`s of 10,000 numbers in step, each number"),
    ("step-12-large", "12 `ArrayBounded`s of 300,000 numbers in step, each number"),
    ("step-dynamic-6", "6 `ArrayDynamic`s of 10,000 numbers in step, each number"),
    ("step-dynamic-12", "12 `ArrayDynamic`s of 10,000 numbers in step, each number"),
    ("columns-12", "12 columns of 10,000 entities in step, each number"),
    ("copy", "Read one `ArrayDynamic` and write the next, 1,000 items"),
    ("wide", "Read a random one of 30,000 items of 64 bytes, `ArrayDynamic`"),
    ("wide-bounded", "The same, `ArrayBounded`"),
    ("step-dynamic-12-lines", "The 12 `ArrayDynamic`s in step, each from 128 bytes further on than the one before"),
    ("copy-near", "Read one `ArrayDynamic` and write the next, from 128 bytes further on"),
    ("chain-16K", "16 KB"),
    ("chain-256K", "256 KB"),
    ("chain-8M", "8 MB"),
    ("chain-128M", "128 MB"),
    ("add-128", "`Add` to a random one of 128 arrays"),
    ("read-128", "Read the first item of a random one of 128 arrays"),
    ("add-256-by-16", "`Add` to a random one of 256 arrays, each 16 after the one before"),
    ("read-256-by-16", "Read the first item of a random one of those 256"),
    ("add-1024", "`Add` to a random one of 1,024 arrays"),
    ("read-1024", "Read the first item of a random one of 1,024 arrays"),
    ("add-4096", "`Add` to a random one of 4,096 arrays"),
    ("read-4096", "Read the first item of a random one of 4,096 arrays"),
    ("read-32-by-89", "Read the first item of a random one of 32 arrays, each 89 after the one before"),
    ("make-new", "Make an array that needs a new stack, and add one item")
];
var newIn392 = 18..29;
var ofTheComputer = 47..51;
string[] ofSlowMemory = ["get-100000x10", "e-destroy", "e-tag", "wide", "wide-bounded"];
(string Name, string Recording)[] games =
[
    ("ArenaOS", "arenaos-storm.txt"),
    ("PlanetOS", "planetos-256x.txt")
];
var ofTheGames = versions;

Console.OutputEncoding = Encoding.UTF8;
var layoutCount = args.Select(argument => int.TryParse(argument, CultureInfo.InvariantCulture, out var count) ? count : 0).Append(0).Max();
layoutCount = layoutCount == 0 ? DefaultLayoutCount : layoutCount;
var hasArrays = !args.Contains("games") && !args.Contains("slow");
var hasSlowMemory = !args.Contains("games") && !args.Contains("arrays");
var hasGames = !args.Contains("arrays") && !args.Contains("slow");
var root = Path.GetFullPath(Path.Combine((string)AppContext.GetData("EntryPointFileDirectoryPath")!, "..", "..", ".."));
var temp = Directory.CreateTempSubdirectory("dna-").FullName;
temp = OperatingSystem.IsMacOS() && temp.StartsWith("/var/", StringComparison.Ordinal) ? "/private" + temp : temp;
var programs = Directory.CreateDirectory(Path.Combine(temp, "programs")).FullName;
var extension = OperatingSystem.IsWindows() ? ".exe" : string.Empty;
(string Tree, bool HasChecks)[] builds = [("392", true), ("hint", true), ("closer", true)];
var times = new Dictionary<(string Program, string Case, int Layout), double>();
var runs = new List<(string Program, string Case, double Nanoseconds)>();
var report = new StringBuilder();
var resultPath = Path.Combine(root, "large-pages", OperatingSystem.IsWindows() ? "windows-dna.md" : "macos-dna.md");
var restCount = MostRests;

Write($"{Computer.ReadName()}. Layouts of the code: {layoutCount}.");
Console.WriteLine($"The logs are in {temp}");
try
{
    foreach (var (tree, commit, _) in versions)
    {
        if (!Run(root, $"git-worktree-{tree}", "git", ["worktree", "add", "--quiet", "--detach", GetFolder(tree), commit]))
        {
            return 1;
        }
    }

    if (hasArrays || hasSlowMemory)
    {
        foreach (var (tree, _, _) in versions)
        {
            CopyCases(GetFolder(tree), tree != "main");
        }

        for (var layout = 1; layout <= (hasArrays ? layoutCount : 1); layout++)
        {
            foreach (var (tree, _, _) in versions)
            {
                WritePadding(GetFolder(tree), layout);
            }

            if (!BuildArrays(layout))
            {
                return 1;
            }
        }

    }

    if (hasArrays)
    {
        TimeArrays();
        WriteArrays();
    }

    if (hasSlowMemory)
    {
        TimeSlowMemory();
        WriteSlowMemory();
    }

    if (hasGames)
    {
        if (!BuildAll(ofTheGames.Select(version => version.Name), BuildGames))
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
    foreach (var tree in versions.Select(version => GetFolder(version.Name)).Where(Directory.Exists))
    {
        RemoveBuilds(tree);
        _ = Run(root, "git-worktree-remove", "git", ["worktree", "remove", "--force", tree]);
    }
}

string GetFolder(string tree)
{
    return Path.Combine(temp, tree);
}

void RemoveBuilds(string tree)
{
    var artifacts = Path.Combine(tree, "artifacts");
    if (!Directory.Exists(artifacts))
    {
        return;
    }

    try
    {
        Directory.Delete(artifacts, true);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine($"Some of what was built stays in {tree}: {exception.Message}");
    }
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
        .Where(name => !name.Contains('.', StringComparison.Ordinal) && !name.Contains('{', StringComparison.Ordinal) && !name.EndsWith("Padding", StringComparison.Ordinal) && !name.Contains("New", StringComparison.Ordinal))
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
        var trees = builds.Where(build => build.HasChecks == hasChecks).Select(build => build.Tree);
        if (!BuildAll(trees, (folder, tree) => BuildArraysIn(folder, GetProgramName(tree, hasChecks), layout, hasChecks)))
        {
            return false;
        }
    }

    return true;
}

bool BuildAll(IEnumerable<string> trees, Func<string, string, bool> build)
{
    var failedCount = 0;
    var threads = trees.Select(tree => new Thread(() => _ = build(GetFolder(tree), tree) ? 0 : Interlocked.Increment(ref failedCount))).ToArray();
    foreach (var thread in threads)
    {
        thread.Start();
    }

    foreach (var thread in threads)
    {
        thread.Join();
    }

    return failedCount == 0;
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
                if (IsTimed(tree, hasChecks, number))
                {
                    TimeCase(GetProgramName(tree, hasChecks), number, layout);
                }
            }
        }
    }
}

bool IsTimed(
    string tree,
    bool hasChecks,
    int number)
{
    if (IsIn(ofTheComputer, number))
    {
        return tree == "392" && hasChecks;
    }

    return tree != "main" || !IsIn(newIn392, number);
}

bool IsIn(Range range, int number)
{
    return number >= range.Start.Value && number < range.End.Value;
}

void TimeCase(
    string program,
    int number,
    int layout)
{
    var name = cases[number].Name;
    var best = times.GetValueOrDefault((program, name, layout), double.MaxValue);
    times[(program, name, layout)] = Math.Min(best, RunCase(program, number, layout));
}

double RunCase(
    string program,
    int number,
    int layout)
{
    var output = Start(Path.Combine(programs, $"{program}-{layout}{extension}"), [number.ToString(CultureInfo.InvariantCulture)], out _);
    var match = Regex.Match(output, $@"info: {Regex.Escape(cases[number].Name)}: ([\d.]+) ns");
    return match.Success ? double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : double.NaN;
}

void TimeSlowMemory()
{
    Thread.Sleep(TimeSpan.FromSeconds(SecondsAfterBuilding));
    for (var round = 0; round < RoundsOfSlowMemory; round++)
    {
        Rest($"Round {round + 1} of slow memory");
        foreach (var name in ofSlowMemory)
        {
            var number = Array.FindIndex(cases, item => item.Name == name);
            for (var i = 0; i < versions.Length; i++)
            {
                var program = versions[(round + i) % versions.Length].Name;
                runs.Add((program, name, RunCase(program, number, 1)));
            }
        }
    }
}

void TimeGames()
{
    Thread.Sleep(TimeSpan.FromSeconds(SecondsAfterBuilding));
    for (var round = 1; round <= RoundsOfAGame; round++)
    {
        Rest($"Round {round} of the games");
        foreach (var (game, recording) in games)
        {
            for (var i = 0; i < ofTheGames.Length; i++)
            {
                var tree = ofTheGames[(round + i) % ofTheGames.Length].Name;
                var program = GetBuiltProgram(GetFolder(tree), "Games." + game);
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
    for (var i = 0; i < restCount && heat.IsSlowed == true; i++)
    {
        Thread.Sleep(TimeSpan.FromSeconds(SecondsBetweenRests));
        heat = Computer.ReadHeat();
    }

    restCount = heat.IsSlowed == true ? 0 : MostRests;
    Console.WriteLine($"{what}: {Computer.ReadLoad()}, {heat.Text}");
}

void WriteArrays()
{
    Write("\nEach is the middle of the layouts, and the lowest and the highest. A difference that's smaller than those ranges isn't one.");
    var titles = builds.Select(build => versions.First(version => version.Name == build.Tree).Title + (build.HasChecks ? string.Empty : ", no checks"));
    Write($"\n| Nanoseconds, or as it says | {string.Join(" | ", titles)} |\n|---|{string.Concat(builds.Select(_ => "---|"))}");
    foreach (var (name, text) in cases[..ofTheComputer.Start].Concat(cases[ofTheComputer.End..]))
    {
        Write($"| {text} | {string.Join(" | ", builds.Select(build => Format(GetProgramName(build.Tree, build.HasChecks), name)))} |");
    }

    Write("\nWhat a read costs on this computer, when it waits for the one before it and goes to a random place:");
    Write("\n| In this much memory | Nanoseconds |\n|---|---|");
    foreach (var (name, text) in cases[ofTheComputer])
    {
        Write($"| {text} | {Format("392", name)} |");
    }
}

void WriteSlowMemory()
{
    Write($"\nIn some runs, Windows gives slow memory. Each is the middle of {RoundsOfSlowMemory} runs, the lowest and the highest, and how many runs were slow: they took more than {SlowFactor} times as long as the fastest one of the row.");
    Write($"\n| Nanoseconds | {string.Join(" | ", versions.Select(version => version.Title))} |\n|---|{string.Concat(versions.Select(_ => "---|"))}");
    foreach (var name in ofSlowMemory)
    {
        var fastest = runs.Where(run => run.Case == name && !double.IsNaN(run.Nanoseconds)).Select(run => run.Nanoseconds).DefaultIfEmpty(double.NaN).Min();
        var cells = versions.Select(version => FormatRuns(runs.Where(run => run.Program == version.Name && run.Case == name).Select(run => run.Nanoseconds), fastest));
        Write($"| {cases.First(item => item.Name == name).Text} | {string.Join(" | ", cells)} |");
    }
}

string FormatRuns(IEnumerable<double> nanoseconds, double fastest)
{
    var sorted = nanoseconds.Order().ToArray();
    var slowCount = sorted.Count(time => time > fastest * SlowFactor);
    return sorted.Any(double.IsNaN)
        ? "failed"
        : string.Create(CultureInfo.InvariantCulture, $"{sorted[sorted.Length / 2]:0.00} ({sorted[0]:0.00}–{sorted[^1]:0.00}), {slowCount} slow");
}

void WriteGames()
{
    Write($"\nEach is the middle of {RoundsOfAGame} runs, and the shortest and the longest.");
    Write($"\n| Seconds to replay | {string.Join(" | ", ofTheGames.Select(version => version.Title))} |\n|---|{string.Concat(ofTheGames.Select(_ => "---|"))}");
    foreach (var (game, _) in games)
    {
        Write($"| {game} | {string.Join(" | ", ofTheGames.Select(version => Format(version.Name, game)))} |");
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
