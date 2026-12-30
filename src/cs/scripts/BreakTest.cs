#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text.RegularExpressions;

const int MostSeconds = 60;
const int MostLines = 8;
const int MostLinesOfAFailure = 20;

if (args.Length == 0)
{
    Console.Error.WriteLine("Usage: dotnet BreakTest.cs <test project, such as Dna.Framework.Memory.Tests> [options of dotnet test, such as --filter-class \"*MemoryTests\"]");
    return 1;
}

var scriptFolder = (string)AppContext.GetData("EntryPointFileDirectoryPath")!;
Directory.SetCurrentDirectory(Path.Combine(scriptFolder, ".."));
var project = $"tests/{args[0]}";
var logPath = Path.Combine(Directory.CreateTempSubdirectory("break-test-").FullName, "output.log");

if (Run(["build", project]) != 0)
{
    var errors = FindLines(@"\w+\.cs\(\d+,\d+\): error [^\[]*");
    return errors.Length == 0 ? Fail("The build failed, but not because of the code") : Fail("The code doesn't compile", errors);
}

var exitCode = Run(["test", "--project", project, "--no-build", .. args.Skip(1)]);
switch (exitCode)
{
    case null:
        Console.WriteLine($"noticed: the tests hung for {MostSeconds} seconds");
        break;
    case 0:
        Console.WriteLine("not noticed: every test passed");
        break;
    case 4 or 5 or 8 or 10:
        return Fail($"No test ran: exit code {exitCode}");
    default:
        Console.WriteLine($"noticed: exit code {exitCode}");
        WriteLines(FindLines(@"^ *failed .*|.*crit:.*|Tests\.\w+Tests\.\w+"));
        break;
}

Console.WriteLine($"The output is in {logPath}");
return 0;

int? Run(string[] arguments)
{
    using var log = File.OpenHandle(logPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
    var startInfo = new ProcessStartInfo("dotnet", arguments)
    {
        StandardOutputHandle = log,
        StandardErrorHandle = log
    };
    using var process = Process.Start(startInfo)!;
    if (arguments[0] == "build")
    {
        process.WaitForExit();
    }
    else if (!process.WaitForExit(TimeSpan.FromSeconds(MostSeconds)))
    {
        process.Kill(entireProcessTree: true);
        process.WaitForExit();
        return null;
    }

    return process.ExitCode;
}

string[] FindLines(string pattern)
{
    return [.. File.ReadLines(logPath).Select(line => Regex.Match(line, pattern)).Where(match => match.Success).Select(match => match.Value.Trim()).Distinct().Take(MostLines)];
}

int Fail(string problem, string[]? lines = null)
{
    Console.WriteLine($"{problem}. The output is in {logPath}");
    WriteLines(lines ?? [.. File.ReadLines(logPath).TakeLast(MostLinesOfAFailure)]);
    return 1;
}

static void WriteLines(string[] lines)
{
    foreach (var line in lines)
    {
        Console.WriteLine($"  {line}");
    }
}
