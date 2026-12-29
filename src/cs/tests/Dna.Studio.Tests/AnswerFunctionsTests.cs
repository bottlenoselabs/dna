// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Studio.Tests;

public sealed class AnswerFunctionsTests
{
    private const string Stream =
        """
        {"type":"system","subtype":"init","tools":[],"session_id":"0128a83a"}
        {"type":"stream_event","event":{"type":"content_block_start","index":0,"content_block":{"type":"thinking","thinking":""}},"session_id":"0128a83a"}
        {"type":"stream_event","event":{"type":"content_block_delta","index":0,"delta":{"type":"signature_delta","signature":"abc"}},"session_id":"0128a83a"}
        {"type":"stream_event","event":{"type":"content_block_start","index":1,"content_block":{"type":"text","text":""}},"session_id":"0128a83a"}
        {"type":"stream_event","event":{"type":"content_block_delta","index":1,"delta":{"type":"text_delta","text":"Hello"}},"session_id":"0128a83a"}
        {"type":"stream_event","event":{"type":"content_block_delta","index":1,"delta":{"type":"text_delta","text":" \"planète\"\n"}},"session_id":"0128a83a"}
        {"type":"stream_event","event":{"type":"content_block_stop","index":1},"session_id":"0128a83a"}
        {"type":"assistant","message":{"content":[{"type":"text","text":"Hello \"planète\"\n"}]},"session_id":"0128a83a"}
        {"session_id":"0128a83a","usage":{},"is_error":false,"subtype":"success","result":"Hello \"planète\"\n","type":"result"}

        """;

    [Fact]
    public void GivenAnAnswer_WhenItIsReadInPartsOfAnySize_ThenItIsWholeAndOnlyThereOnce()
    {
        var bytes = Encoding.UTF8.GetBytes(Stream);
        for (var partLength = 1; partLength <= bytes.Length; partLength++)
        {
            using var read = new ReadAnswer(bytes, partLength);

            Assert.Equal("Hello \"planète\"\n", read.Answer);
            Assert.Equal(string.Empty, read.Problem);
            Assert.Equal("0128a83a", read.Session);
            Assert.True(read.Reader.IsDone);
        }
    }

    [Fact]
    public void GivenAResultLongerThanALineCanBe_WhenItIsRead_ThenTheAnswerIsStillDone()
    {
        var result = CreateDelta("Hello") + "{\"is_error\":false,\"result\":\"" + new string('a', 100_000) + "\",\"type\":\"result\"}\n";

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(result + "{\"type\":\"system\",\"session_id\":\"0128a83a\"}\n"), 4096);

        Assert.True(read.Reader.IsDone);
        Assert.Equal(string.Empty, read.Problem);
        Assert.Equal("0128a83a", read.Session);
    }

    [Theory]
    [InlineData("\"api_error\":\"no_credential\",\"result\":\"Not logged in\"", "Claude Code isn't signed in. Run 'claude auth login' in a terminal, then ask again.")]
    [InlineData("\"api_error\":null,\"result\":\"Credit balance is too low\"", "Credit balance is too low")]
    [InlineData("\"subtype\":\"error_during_execution\"", "Claude Code ended with an error. Its messages are in DNA Studio's terminal.")]
    public void WhenTheResultIsAnError_ThenItIsTheProblem(string fields, string problem)
    {
        var result = "{\"is_error\":true," + fields + ",\"type\":\"result\"}\n";

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(result), result.Length);

        Assert.Equal(problem, read.Problem);
        Assert.True(read.Reader.IsDone);
    }

    [Fact]
    public void WhenClaudeCodeRepliesItself_ThenItsReplyIsTheProblem()
    {
        var result = "{\"is_error\":false,\"result\":\"/clear isn't available in this environment.\",\"type\":\"result\"}\n";

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(result), result.Length);

        Assert.Equal("/clear isn't available in this environment.", read.Problem);
        Assert.Equal(string.Empty, read.Answer);
    }

    [Fact]
    public void GivenAnAnswerThatQuotesAnError_WhenItIsRead_ThenThereIsNoProblem()
    {
        var lines =
            """
            {"type":"stream_event","event":{"delta":{"type":"text_delta","text":"{\"is_error\":true}"}}}
            {"is_error":false,"result":"{\"is_error\":true}","type":"result"}

            """;

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(lines), lines.Length);

        Assert.Equal("{\"is_error\":true}", read.Answer);
        Assert.Equal(string.Empty, read.Problem);
    }

    [Theory]
    [InlineData("rate_limit", "")]
    [InlineData("authentication_failed", "Anthropic didn't accept Claude Code's sign-in. Run 'claude auth login' in a terminal, or change ANTHROPIC_API_KEY if you set it.")]
    public void WhenClaudeCodeTriesAgain_ThenOnlyASignInThatIsNotAcceptedIsAProblem(string error, string problem)
    {
        var retry = "{\"type\":\"system\",\"subtype\":\"api_retry\",\"error\":\"" + error + "\"}\n";

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(retry), retry.Length);

        Assert.Equal(AnswerStatus.Retrying, read.Reader.Status);
        Assert.Equal(problem, read.Problem);
    }

    [Fact]
    public void WhenClaudeThinks_ThenItIsThinking()
    {
        var start = "{\"type\":\"stream_event\",\"event\":{\"content_block\":{\"type\":\"thinking\"}}}\n";

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(start), start.Length);

        Assert.Equal(AnswerStatus.Thinking, read.Reader.Status);
    }

    [Fact]
    public void GivenAPartThatDoesNotAllFit_WhenAShorterOneComes_ThenItIsLeftOut()
    {
        var lines = CreateDelta("Hello") + CreateDelta(new string('a', ReadAnswer.TextCapacity)) + CreateDelta(" planet");

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(lines), lines.Length);

        Assert.StartsWith("Helloaaa", read.Answer, StringComparison.Ordinal);
        Assert.EndsWith("aaa", read.Answer, StringComparison.Ordinal);
        Assert.True(read.Reader.IsFull);
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public void GivenAReplyLongerThanAProblemCanBe_WhenItIsRead_ThenItsStartIsTheProblem(string isError)
    {
        var result = "{\"is_error\":" + isError + ",\"result\":\"" + new string('a', 5000) + "\",\"type\":\"result\"}\n";

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(result), result.Length);

        Assert.StartsWith("aaa", read.Problem, StringComparison.Ordinal);
        Assert.EndsWith("aaa", read.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenPartOfAnAnswer_WhenTheResultIsAnError_ThenItIsTheProblem()
    {
        var lines = CreateDelta("Hello") + "{\"is_error\":true,\"result\":\"Overloaded\",\"type\":\"result\"}\n";

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(lines), lines.Length);

        Assert.Equal("Hello", read.Answer);
        Assert.Equal("Overloaded", read.Problem);
    }

    [Fact]
    public void GivenASignInThatIsNotAccepted_WhenTheResultIsAnError_ThenOnlyTheResultIsTheProblem()
    {
        var lines = "{\"type\":\"system\",\"subtype\":\"api_retry\",\"error\":\"authentication_failed\"}\n{\"is_error\":true,\"result\":\"Not logged in\"}\n";

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(lines), lines.Length);

        Assert.Equal("Not logged in", read.Problem);
    }

    [Fact]
    public void WhenClaudeCodeStarts_ThenItIsStillWaiting()
    {
        var start = "{\"type\":\"system\",\"subtype\":\"init\"}\n";

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(start), start.Length);

        Assert.Equal(AnswerStatus.Waiting, read.Reader.Status);
    }

    [Fact]
    public void WhenALineIsNotFromClaudeCode_ThenItIsLeftOut()
    {
        var lines = "Warning: text\n\n[]\n" + CreateDelta("Hello");

        using var read = new ReadAnswer(Encoding.UTF8.GetBytes(lines), lines.Length);

        Assert.Equal("Hello", read.Answer);
        Assert.Equal(string.Empty, read.Problem);
    }

    private static string CreateDelta(string text)
    {
        return "{\"type\":\"stream_event\",\"event\":{\"delta\":{\"type\":\"text_delta\",\"text\":\"" + text + "\"}}}\n";
    }
}
