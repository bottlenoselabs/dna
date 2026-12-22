#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

const string NoreplyDomain = "@users.noreply.github.com";
const string GitHubEmail = "noreply@github.com";
const string AiNames = @"claude (code|opus|sonnet|haiku|fable)|\bclaude\W*(<|$)|claude\.(ai|com)|@(anthropic|openai|cursor)\.com|\b(opencode|codex|chatgpt|copilot|cursor|gemini|aider|windsurf|devin-ai|google-labs-jules)\b";
const string AiAttribution = $@"^\W*(co-authored-by:|assisted-by:|generated (with|by|using)\b).*({AiNames})";

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet CheckCommits.cs <repository, such as bottlenoselabs/dna> <pull request's number>");
    return 1;
}

var startInfo = new ProcessStartInfo("gh", ["api", "--paginate", "--slurp", $"repos/{args[0]}/pulls/{args[1]}/commits"])
{
    RedirectStandardOutput = true
};
using var process = Process.Start(startInfo)!;
var json = process.StandardOutput.ReadToEnd();
process.WaitForExit();
if (process.ExitCode != 0)
{
    Console.WriteLine("::error::GitHub didn't give the pull request's commits.");
    return 1;
}

var commitCount = 0;
var problemCount = 0;
using var pages = JsonDocument.Parse(json);
foreach (var item in pages.RootElement.EnumerateArray().SelectMany(page => page.EnumerateArray()))
{
    commitCount++;
    var id = item.GetProperty("sha").GetString()![..7];
    var commit = item.GetProperty("commit");
    var verification = commit.GetProperty("verification");
    Check(verification.GetProperty("verified").GetBoolean(), $"{id} isn't signed, or GitHub can't verify it: {verification.GetProperty("reason").GetString()}.");
    Check(GetEmail(commit, "author").EndsWith(NoreplyDomain, StringComparison.Ordinal), $"{id} has an author without a GitHub noreply email.");
    var committerEmail = GetEmail(commit, "committer");
    Check(committerEmail == GitHubEmail || committerEmail.EndsWith(NoreplyDomain, StringComparison.Ordinal), $"{id} has a committer without a GitHub noreply email.");
    Check(!Regex.IsMatch(commit.GetProperty("message").GetString()!, AiAttribution, RegexOptions.IgnoreCase | RegexOptions.Multiline), $"{id} names an AI tool.");
}

Check(commitCount != 0, "The pull request has no commits.");
Console.WriteLine($"{commitCount} commits checked, {problemCount} problems.");
return problemCount == 0 ? 0 : 1;

void Check(bool isRight, string problem)
{
    if (!isRight)
    {
        problemCount++;
        Console.WriteLine($"::error::{problem}");
    }
}

static string GetEmail(JsonElement commit, string person)
{
    return commit.GetProperty(person).GetProperty("email").GetString()!;
}
