#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

const string BrowserOption = "--browser";
const string SafariOption = "--safari";
const string PublishedArenaOS = "artifacts/zero-cs/wasm/publish/Games.ArenaOS/release";
const string PublishedPlanetOS = "artifacts/zero-cs/wasm/publish/Games.PlanetOS/release";
const string PublishedTriangle = "artifacts/zero-cs/wasm/publish/Examples.Triangle/release";
const string Assetyard = "src/cs/production/tools/Assetyard";
const string BrowserPlay = "src/cs/production/tools/BrowserPlay/BrowserPlay.cs";
const string Chrome = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome";
const string PlayTest = ".github/scripts/play-test.sh";
const string QuickPressTest = ".github/scripts/quick-press-test.sh";
const string FiberCrashTest = ".github/scripts/fiber-crash-test.sh";
const string SwapTest = ".github/scripts/swap-test.sh";
const string StopGame = "src/cs/scripts/StopGame.cs";
const string Safari = "/usr/bin/safaridriver";
const string TestRunner = "src/cs/tests/Dna.Testing.Runner";
const string Triangle = "src/cs/examples/Triangle";
const string Inputs = "src/cs/examples/Inputs";
const string Shapes = "src/cs/examples/Shapes";
const string Swarm = "src/cs/examples/Swarm";
const string ArenaOS = "src/cs/games/ArenaOS";
const string PlanetOS = "src/cs/games/PlanetOS";
const string Studio = "src/cs/production/studio/Dna.Studio";
const int MostLinesOfAFailure = 40;

if (args.Length > 1 || args.Except([BrowserOption, SafariOption]).Any())
{
    Console.Error.WriteLine($"Usage: dotnet TestBeforePush.cs [{BrowserOption} | {SafariOption}]");
    return 1;
}

WaitForEarlierChecks();

if (args.Contains(SafariOption) && Process.GetProcessesByName("Safari").Length != 0)
{
    Console.Error.WriteLine("Quit Safari first: it can only be tested when it isn't open.");
    return 1;
}

var scriptFolder = (string)AppContext.GetData("EntryPointFileDirectoryPath")!;
Directory.SetCurrentDirectory(Path.Combine(scriptFolder, "..", "..", ".."));
Environment.SetEnvironmentVariable("CI", "true");

var time = Stopwatch.StartNew();
var logFolder = Directory.CreateTempSubdirectory("test-before-push-").FullName;
string[] games = [Triangle, Inputs, Shapes, Swarm, PlanetOS, ArenaOS, Studio];
string[] withoutAGpu = ["--no-gpu"];
var isPassed = args.Length == 0 || PublishForBrowser();
if (isPassed && args.Contains(SafariOption))
{
    isPassed = PlayInSafari();
}

if (isPassed && args.Length != 0)
{
    isPassed = PlayInChrome();
}

Environment.SetEnvironmentVariable("MTL_DEBUG_LAYER", "1");
isPassed = isPassed && Build() && TestAndBuildGames() && Play("play", PlayTest, []) && PressQuickly() && SwapSystems() && BuildStopGame() && Play("stop", StopGame, withoutAGpu);

Console.WriteLine($"{(isPassed ? "Everything passed" : "FAILED")} in {(int)time.Elapsed.TotalSeconds}s. The logs are in {logFolder}.");
return isPassed ? 0 : 1;

void WaitForEarlierChecks()
{
    var thisCheck = Process.GetCurrentProcess();
    var startTime = thisCheck.StartTime;
    var earlierChecks = Process.GetProcessesByName(thisCheck.ProcessName).Where(check => check.StartTime < startTime).ToList();
    if (earlierChecks.Count != 0)
    {
        Console.WriteLine($"Waiting for the checks that started before this one: {earlierChecks.Count}.");
    }

    foreach (var check in earlierChecks)
    {
        check.WaitForExit();
    }
}

bool Build()
{
    return RunInOrder(
    [
        new Step("Cook the assets", "dotnet", ["run", "--project", Assetyard, "--", "cook", "src/cs"]),
        new Step("Build in Debug", "dotnet", ["build", "src/cs"]),
        new Step("Build in Release", "dotnet", ["build", "src/cs", "-c", "Release"])
    ]);
}

bool TestAndBuildGames()
{
    var steps = new List<Step>();
    foreach (var game in games)
    {
        var name = GetProjectName(game);
        steps.Add(new Step($"Build {name}", "dotnet", ["build", game, "-c", "Release"]));
        steps.Add(new Step($"Build {name} in Debug for Windows", "dotnet", ["build", game, "-c", "Debug", "-p:ZeroTarget=win-x64"]));
    }

    steps.Add(new Step("Build Examples.Triangle in Debug", "dotnet", ["build", Triangle, "-c", "Debug"]));

    Step[] tests =
    [
        new Step("Test in Debug", "dotnet", ["test", "--project", "src/cs", "--no-build"]),
        new Step("Test in Release", "dotnet", ["test", "--project", "src/cs", "--no-build", "-c", "Release"])
    ];
    Step[] testsWithoutAGpu =
    [
        new Step("Test without a GPU", "env", ["DNA_TESTS_NO_GPU=1", "dotnet", "test", "--project", "src/cs", "--no-build", "-c", "Release"])
    ];
    return RunBeside(tests, () => RunInOrder(steps)) && RunBeside(testsWithoutAGpu, TestWithZeroCSharp);
}

bool TestWithZeroCSharp()
{
    return RunInOrder(
    [
        new Step("Test with Zero C# in Debug", "dotnet", ["run", "--project", TestRunner, "-c", "Debug", "-p:IsZeroCSharp=true"]),
        new Step("Test with Zero C# in Release", "dotnet", ["run", "--project", TestRunner, "-c", "Release", "-p:IsZeroCSharp=true"]),
        new Step("crash on a fiber in Debug", FiberCrashTest, ["artifacts/zero-cs/bin/Dna.Testing.Runner/debug/Dna.Testing.Runner"]),
        new Step("crash on a fiber in Release", FiberCrashTest, ["artifacts/zero-cs/bin/Dna.Testing.Runner/release/Dna.Testing.Runner"]),
        new Step("Build the tests with Zero C# in Debug for Windows", "dotnet", ["build", TestRunner, "-c", "Debug", "-p:IsZeroCSharp=true", "-p:ZeroTarget=win-x64"]),
        new Step("Build the tests with Zero C# in Debug for Linux", "dotnet", ["build", TestRunner, "-c", "Debug", "-p:IsZeroCSharp=true", "-p:ZeroTarget=linux-x64"])
    ]);
}

bool SwapSystems()
{
    string[] names = [GetProjectName(PlanetOS), GetProjectName(ArenaOS)];
    return RunInOrder([.. names.Select(name => new Step($"swap the systems of {name}", SwapTest, [$"artifacts/zero-cs/bin/{name}/release", name, .. withoutAGpu]))]);
}

bool BuildStopGame()
{
    return Run(new Step("Build StopGame", "dotnet", ["build", StopGame]));
}

bool Play(
    string test,
    string script,
    string[] options)
{
    var steps = new List<Step>();
    foreach (var game in games)
    {
        var name = GetProjectName(game);
        steps.Add(new Step($"{test} {name}", script, [name, $"artifacts/zero-cs/bin/{name}/release/{name}", .. options]));
    }

    steps.Add(new Step($"{test} Examples.Triangle in Debug", script, ["Examples.Triangle", "artifacts/zero-cs/bin/Examples.Triangle/debug/Examples.Triangle", .. options]));
    return RunTogether(steps);
}

bool PressQuickly()
{
    var name = GetProjectName(ArenaOS);
    return Run(new Step($"press quickly in {name}", QuickPressTest, [name, $"artifacts/zero-cs/bin/{name}/release/{name}", .. withoutAGpu]));
}

bool PublishForBrowser()
{
    return RunInOrder(
    [
        new Step("Publish Games.ArenaOS for a browser", "dotnet", ["publish", ArenaOS, "-p:ZeroTarget=wasm"]),
        new Step("play Games.ArenaOS with WebAssembly", ".github/scripts/play-wasm-test.sh", ["Games.ArenaOS", PublishedArenaOS, .. withoutAGpu]),
        new Step("Publish Games.PlanetOS for a browser", "dotnet", ["publish", PlanetOS, "-p:ZeroTarget=wasm"]),
        new Step("Publish Examples.Triangle for a browser", "dotnet", ["publish", Triangle, "-p:ZeroTarget=wasm"]),
        new Step("Build BrowserPlay", "dotnet", ["build", BrowserPlay])
    ]);
}

bool PlayInSafari()
{
    return RunInOrder(
    [
        new Step("play Games.ArenaOS in Safari", "dotnet", [BrowserPlay, Safari, PublishedArenaOS, Path.Combine(logFolder, "arenaos-safari.png"), "--hold", "Enter,KeyD"]),
        new Step("play Games.PlanetOS in Safari", "dotnet", [BrowserPlay, Safari, PublishedPlanetOS, Path.Combine(logFolder, "planetos-safari.png")]),
        new Step("play Examples.Triangle in Safari", "dotnet", [BrowserPlay, Safari, PublishedTriangle, Path.Combine(logFolder, "triangle-safari.png")])
    ]);
}

bool PlayInChrome()
{
    return RunTogether(
    [
        new Step("play Games.ArenaOS in Chrome", "dotnet", [BrowserPlay, Chrome, PublishedArenaOS, Path.Combine(logFolder, "arenaos.png"), "--hold", "Gamepad0,Digit2"]),
        new Step("play Games.PlanetOS in Chrome", "dotnet", [BrowserPlay, Chrome, PublishedPlanetOS, Path.Combine(logFolder, "planetos.png")]),
        new Step("play Examples.Triangle in Chrome", "dotnet", [BrowserPlay, Chrome, PublishedTriangle, Path.Combine(logFolder, "triangle.png")])
    ]);
}

bool RunInOrder(IEnumerable<Step> steps)
{
    return steps.All(Run);
}

bool RunBeside(Step[] tests, Func<bool> runOthers)
{
    var areTestsPassed = false;
    var thread = new Thread(() => areTestsPassed = RunTogether(tests));
    thread.Start();
    var areOthersPassed = runOthers();
    thread.Join();
    return areTestsPassed && areOthersPassed;
}

bool RunTogether(IEnumerable<Step> steps)
{
    var failureCount = 0;
    var threads = new List<Thread>();
    foreach (var step in steps)
    {
        var thread = new Thread(() =>
        {
            if (!Run(step))
            {
                Interlocked.Increment(ref failureCount);
            }
        });
        thread.Start();
        threads.Add(thread);
    }

    foreach (var thread in threads)
    {
        thread.Join();
    }

    return failureCount == 0;
}

bool Run(Step step)
{
    var stepTime = Stopwatch.StartNew();
    var logPath = Path.Combine(logFolder, step.Name + ".log");
    var log = File.OpenHandle(logPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
    var startInfo = new ProcessStartInfo(step.Program, step.Arguments)
    {
        StandardOutputHandle = log,
        StandardErrorHandle = log
    };
    var process = Process.Start(startInfo)!;
    process.WaitForExit();
    var isStepPassed = process.ExitCode == 0;
    process.Dispose();
    log.Dispose();

    var seconds = (int)stepTime.Elapsed.TotalSeconds;
    if (isStepPassed)
    {
        Console.WriteLine($"passed  {seconds}s  {step.Name}");
        return true;
    }

    var lastLines = string.Join(Environment.NewLine, File.ReadLines(logPath).TakeLast(MostLinesOfAFailure));
    Console.WriteLine($"FAILED  {seconds}s  {step.Name}: {logPath}{Environment.NewLine}{lastLines}");
    return false;
}

static string GetProjectName(string folder)
{
    return Path.GetFileNameWithoutExtension(Directory.GetFiles(folder, "*.csproj").Single());
}

internal sealed record Step(
    string Name,
    string Program,
    string[] Arguments);
