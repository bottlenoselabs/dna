// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Analyzers.Tests;

public sealed class ArrayRefsTests
{
    [Theory]
    [InlineData("ArrayDynamic<int>", "ref int", "ref items[0]")]
    [InlineData("ArrayDynamic<int>", "Span<int>", "items.AsSpan()")]
    [InlineData("ArrayDynamic<int>", "ArrayIterator<int>", "items.GetEnumerator()")]
    [InlineData("ArrayBounded<int>", "ref int", "ref items[0]")]
    [InlineData("ArrayBounded<int>", "Span<int>", "items.AsSpan()")]
    [InlineData("ArrayBounded<int>", "ArrayIterator<int>", "items.GetEnumerator()")]
    [InlineData("ArrayFrozen<int>", "ref int", "ref items[0]")]
    [InlineData("ArrayFrozen<int>", "Span<int>", "items.AsSpan()")]
    [InlineData("ArrayFrozen<int>", "ArrayIterator<int>", "items.GetEnumerator()")]
    public void GivenAFunctionThatReturnsARefIntoAnArray_WhenItIsCompiled_ThenItHasToTakeTheArrayByIn(
        string array,
        string returned,
        string expression)
    {
        var byValue = $"static {returned} Get({array} items) => {expression};";
        var byReference = $"static {returned} Get(in {array} items) => {expression};";

        var errorsByValue = GetErrors(byValue);
        var errorsByReference = GetErrors(byReference);

        Assert.NotEmpty(errorsByValue);
        Assert.Empty(errorsByReference);
    }

    [Theory]
    [InlineData("StringBounded", "ReadOnlySpan<byte>", "text.AsUtf8()")]
    [InlineData("StringBounded", "StringSpan", "text")]
    [InlineData("StringBounded", "StringFormatValue", "text.ToStringFormatValue()")]
    [InlineData("StringBounded", "StringFormatValue", "text")]
    [InlineData("StringBuilder", "ReadOnlySpan<byte>", "text.AsUtf8()")]
    [InlineData("StringBuilder", "StringSpan", "text")]
    [InlineData("StringInline", "StringSpan", "text")]
    public void GivenAFunctionThatReturnsTheTextOfAString_WhenItIsCompiled_ThenItHasToTakeTheStringByIn(
        string type,
        string returned,
        string expression)
    {
        var byValue = $"static {returned} Get({type} text) => {expression};";
        var byReference = $"static {returned} Get(in {type} text) => {expression};";

        var errorsByValue = GetErrors(byValue);
        var errorsByReference = GetErrors(byReference);

        Assert.NotEmpty(errorsByValue);
        Assert.Empty(errorsByReference);
    }

    [Theory]
    [InlineData("CreateStringBounded(8)")]
    [InlineData("CreateStringBuilder()")]
    public void GivenAFunctionThatReturnsTheTextOfAStringOnItsStack_WhenItIsCompiled_ThenItIsAnError(string create)
    {
        var code = $"static ReadOnlySpan<byte> Get() {{ var text = Memory.LocalStack.{create}; _ = text.Append(\"a\"u8); return text.AsUtf8(); }}";

        var errors = GetErrors(code);

        Assert.Equal("CS8168", Assert.Single(errors).Id);
    }

    [Theory]
    [InlineData("static int Sum() { Span<int> found; { var items = ArrayDynamic.Create<int>(Memory.Allocator); found = items.AsSpan(); } return found.Length; }", "CS8168")]
    [InlineData("struct Bag { private ArrayDynamic<int> _items; public Span<int> Items => _items.AsSpan(); }", "CS8170")]
    public void GivenASpanThatOutlivesTheVariableOfItsArray_WhenItIsCompiled_ThenItIsAnError(string code, string id)
    {
        var errors = GetErrors(code);

        Assert.Equal(id, Assert.Single(errors).Id);
    }

    [Theory]
    [InlineData("struct Bag { private ArrayDynamic<int> _items; [UnscopedRef] public Span<int> Items => _items.AsSpan(); }")]
    [InlineData("static ArrayDynamic<int> s_items; static Span<int> Get() => s_items.AsSpan();")]
    [InlineData("static int Count(ArrayDynamic<int> items, bool isOpen) { scoped Span<int> found = default; if (isOpen) { found = items.AsSpan(); } return found.Length; }")]
    public void GivenARefThatDoesNotOutliveItsArray_WhenItIsCompiled_ThenItIsNotAnError(string code)
    {
        var errors = GetErrors(code);

        Assert.Empty(errors);
    }

    private static ImmutableArray<Diagnostic> GetErrors(string members)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var code = $"using System; using System.Diagnostics.CodeAnalysis; using bottlenoselabs.Dna.Framework; static class C {{ {members} }}";
        var compilation = CSharpCompilation.Create(
            "Game",
            [CSharpSyntaxTree.ParseText(code, cancellationToken: cancellationToken)],
            AnalyzerRunner.References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        return [.. compilation.GetDiagnostics(cancellationToken).Where(x => x.Severity == DiagnosticSeverity.Error)];
    }
}
