// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DNAGAME0014;

namespace bottlenoselabs.Dna.Analyzers.Tests.DNAGAME0014;

public sealed class DisposableAnalyzerTests
{
    [Theory]
    [InlineData("struct S : System.IDisposable { public void Dispose() { } }", 1)]
    [InlineData("struct S : System.IAsyncDisposable { public System.Threading.Tasks.ValueTask DisposeAsync() => default; }", 1)]
    [InlineData("interface I : System.IDisposable { }", 1)]
    [InlineData("ref struct S { public void Dispose() { } }", 1)]
    public async Task FindsIt(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new DisposableAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DNAGAME0014", x.Id));
    }

    [Theory]
    [InlineData("struct S { public void Destroy() { } }")]
    [InlineData("struct S { public void Dispose() { } }")]
    public async Task IgnoresTypesThatAreNotDisposable(string code)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new DisposableAnalyzer(), code);

        Assert.Empty(diagnostics);
    }
}
