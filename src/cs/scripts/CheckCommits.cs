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
const string ConventionalSubject = @"^(build|chore|ci|docs|feat|fix|perf|refactor|revert|test)(\([a-z0-9][a-z0-9.-]*\))?!?: \S";
const string ConventionalExample = "fix(jobs): stop a game from hanging";

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet CheckCommits.cs <repository, such as bottlenoselabs/dna> <pull request's number>");
    return 1;
}

var pullRequestPath = $"repos/{args[0]}/pulls/{args[1]}";
var pullRequestJson = ReadFromGitHub(pullRequestPath);
var commitsJson = ReadFromGitHub($"{pullRequestPath}/commits");
if (pullRequestJson is null || commitsJson is null)
{
    Console.WriteLine("::error::GitHub didn't give the pull request and its commits.");
    return 1;
}

var conventionalCommitsStart = new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero);
var commitCount = 0;
var problemCount = 0;
using var pullRequest = JsonDocument.Parse(pullRequestJson);
var title = pullRequest.RootElement[0].GetProperty("title").GetString()!;
Check(Regex.IsMatch(title, ConventionalSubject), $"The pull request's title isn't a conventional commit, such as '{ConventionalExample}'. Change it, then run this job again.");
using var pages = JsonDocument.Parse(commitsJson);
var items = pages.RootElement.EnumerateArray().SelectMany(page => page.EnumerateArray());
foreach (var item in items)
{
    commitCount++;
    var id = item.GetProperty("sha").GetString()![..7];
    var commit = item.GetProperty("commit");
    var verification = commit.GetProperty("verification");
    Check(verification.GetProperty("verified").GetBoolean(), $"{id} isn't signed, or GitHub can't verify it: {verification.GetProperty("reason").GetString()}.");
    Check(GetEmail(commit, "author").EndsWith(NoreplyDomain, StringComparison.Ordinal), $"{id} has an author without a GitHub noreply email.");
    var committerEmail = GetEmail(commit, "committer");
    Check(committerEmail == GitHubEmail || committerEmail.EndsWith(NoreplyDomain, StringComparison.Ordinal), $"{id} has a committer without a GitHub noreply email.");
    var message = commit.GetProperty("message").GetString()!;
    Check(!Regex.IsMatch(message, AiAttribution, RegexOptions.IgnoreCase | RegexOptions.Multiline), $"{id} names an AI tool.");
    var isMerge = item.GetProperty("parents").GetArrayLength() > 1;
    var isOlderThanRule = commit.GetProperty("author").GetProperty("date").GetDateTimeOffset() < conventionalCommitsStart;
    Check(isMerge || isOlderThanRule || Regex.IsMatch(message, ConventionalSubject), $"{id}'s subject isn't a conventional commit, such as '{ConventionalExample}'.");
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

static string? ReadFromGitHub(string path)
{
    var startInfo = new ProcessStartInfo("gh", ["api", "--paginate", "--slurp", path])
    {
        RedirectStandardOutput = true
    };
    using var process = Process.Start(startInfo)!;
    var json = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return process.ExitCode == 0 ? json : null;
}

static string GetEmail(JsonElement commit, string person)
{
    return commit.GetProperty(person).GetProperty("email").GetString()!;
}
