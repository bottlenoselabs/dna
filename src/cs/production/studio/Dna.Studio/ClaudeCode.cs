// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class ClaudeCode
{
    public static ReadOnlySpan<byte> ProgramName => "claude"u8;

    public static ReadOnlySpan<byte> Arguments =>
        "\n-p\n--safe-mode\n--tools=\n--strict-mcp-config\n--disable-slash-commands\n--output-format\nstream-json\n--verbose\n--include-partial-messages\n--system-prompt\n"u8;

    public static ReadOnlySpan<byte> NotStartedProblem =>
        " It needs the claude command, which Claude Code's VS Code extension and desktop app don't add. Install Claude Code for the terminal, then start DNA Studio from a new one."u8;
}
