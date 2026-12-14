// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;

namespace bottlenoselabs.Dna.Analyzers;

internal static class SourceLines
{
    public static async Task<string> GetIndentationUnitAsync(
        Document document,
        CancellationToken cancellationToken)
    {
        var options = await document.GetOptionsAsync(cancellationToken).ConfigureAwait(false);
        return options.GetOption(FormattingOptions.UseTabs, LanguageNames.CSharp)
            ? "\t"
            : new string(' ', options.GetOption(FormattingOptions.IndentationSize, LanguageNames.CSharp));
    }

    public static string GetIndentation(
        SourceText text,
        int position)
    {
        var lineStart = text.Lines.GetLineFromPosition(position).Start;
        return text.ToString(new TextSpan(lineStart, CountSpaces(text, lineStart)));
    }

    public static int CountSpaces(
        SourceText text,
        int start)
    {
        var end = start;
        while (end < text.Length && (text[end] is ' ' or '\t'))
        {
            end++;
        }

        return end - start;
    }

    public static int CountSpacesBefore(
        SourceText text,
        int end)
    {
        var start = end;
        while (start > 0 && (text[start - 1] is ' ' or '\t'))
        {
            start--;
        }

        return end - start;
    }

    public static string GetLineBreak(SourceText text)
    {
        var firstLine = text.Lines[0];
        return firstLine.End == firstLine.EndIncludingLineBreak ? "\n" : text.ToString(TextSpan.FromBounds(firstLine.End, firstLine.EndIncludingLineBreak));
    }
}
