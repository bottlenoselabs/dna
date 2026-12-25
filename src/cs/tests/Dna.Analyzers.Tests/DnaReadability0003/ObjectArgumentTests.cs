// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaReadability0003;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaReadability0003;

public sealed class ObjectArgumentTests
{
    private const string Types = """
        record struct Point { public int X; public int Y; public Inner Inner; }
        struct Inner { public int X; public int Y; }
        struct MTLSize { public int X; public int Y; }
        struct Counter { public int Count; public int Next() => ++Count; }
        class Base
        {
            public Base(Point p = default) { }
            public static Base Shared => new Base();
            public int Number;
            public static int F(Point p) => p.X;
            public static int F(int a, Point p) => a;
            public static int F(Counter a, Point p) => a.Count;
            public static int F(MTLSize size) => size.X;
            public static int Next() => 0;
            public static ref int Get(int index) => throw null;
            public int G(Point p) => p.X;
        }

        """;

    private static readonly CodeFixTester Tester = new(new ObjectArgumentAnalyzer(), new ObjectArgumentCodeFixProvider());

    [Theory]
    [InlineData("int M() { var p = new Point { X = 1, Y = 2 }; return F(p); }")]
    [InlineData("int M() => F(new Point { X = 1 });")]
    [InlineData("int M() => F(new Point());")]
    [InlineData("Point M() => new Point { X = 1, Inner = new Inner { X = 1, Y = 2 } };")]
    [InlineData("(Point, int) M() => (new Point { X = 1, Y = 2 }, 1);")]
    [InlineData("static int s_number = F(new Point { X = 1, Y = 2 });")]
    [InlineData("int Number2 { get; } = F(new Point { X = 1, Y = 2 });")]
    [InlineData("C() : base(new Point { X = 1, Y = 2 }) { }")]
    public async Task GivenObjectsThatTheRuleAllows_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string member)
    {
        Assert.Empty(await Tester.GetDiagnosticsAsync(CodeFixTester.CreateDocument(GetCode(member))));
    }

    [Theory]
    [InlineData("int M() { return F(new Point { X = 1, Y = 2 }); }")]
    [InlineData("int M() => F(new Point { X = 1, Y = 2 });")]
    [InlineData("int M() => F(new() { X = 1, Y = 2 });")]
    [InlineData("int M(Point p) => F(p with { X = 1, Y = 2 });")]
    [InlineData("int M(bool b) => F(b ? new Point { X = 1, Y = 2 } : default);")]
    [InlineData("Base M() => new Base(new Point { X = 1, Y = 2 });")]
    [InlineData("System.Func<int> F2 = () => F(new Point { X = 1, Y = 2 });")]
    public async Task GivenAnObjectInACall_WhenTheCodeIsAnalyzed_ThenItHasAWarning(string member)
    {
        var diagnostic = Assert.Single(await Tester.GetDiagnosticsAsync(CodeFixTester.CreateDocument(GetCode(member))));

        Assert.Equal("DnaReadability0003", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal("This makes an object with 2 properties inside a call: put it in a local variable first", diagnostic.GetMessage(null));
    }

    [Theory]
    [InlineData("F(new Point { X = 1, Y = 2 });", "var point = new Point { X = 1, Y = 2 };\n        F(point);")]
    [InlineData("var n = F(new Point { X = 1, Y = 2 }).GetHashCode();", "var point = new Point { X = 1, Y = 2 };\n        var n = F(point).GetHashCode();")]
    [InlineData("F(number, new Point { X = 1, Y = 2 });", "var point = new Point { X = 1, Y = 2 };\n        F(number, point);")]
    [InlineData("number = F(1, new Point { X = 1, Y = 2 });", "var point = new Point { X = 1, Y = 2 };\n        number = F(1, point);")]
    [InlineData("other.G(old with { X = 1, Y = 2 });", "var point = old with { X = 1, Y = 2 };\n        other.G(point);")]
    [InlineData("F(new MTLSize { X = 1, Y = 2 });", "var mtlSize = new MTLSize { X = 1, Y = 2 };\n        F(mtlSize);")]
    [InlineData("var point = 1; F(new Point { X = 1, Y = 2 });", "var point = 1; F(new Point { X = 1, Y = 2 });")]
    [InlineData("var point = 1;\n        F(new Point { X = 1, Y = 2 });", "var point = 1;\n        var point2 = new Point { X = 1, Y = 2 };\n        F(point2);")]
    [InlineData(
        "F(new Point { X = 1, Y = 2 });\n        F(new Point { X = 3, Y = 4 });",
        "var point = new Point { X = 1, Y = 2 };\n        F(point);\n        var point2 = new Point { X = 3, Y = 4 };\n        F(point2);")]
    [InlineData(
        "F(\n            number,\n            new Point\n            {\n                X = 1,\n                Y = 2\n            });",
        "var point = new Point\n        {\n            X = 1,\n            Y = 2\n        };\n        F(\n            number,\n            point);")]
    public async Task GivenAnObjectInACall_WhenTheFixIsApplied_ThenTheObjectIsInALocal(string statements, string expected)
    {
        Assert.Equal(GetMethod(expected), await Tester.FixAllAsync(GetMethod(statements)));
    }

    [Theory]
    [InlineData("F(Next(), new Point { X = Next(), Y = 2 });")]
    [InlineData("Get(Next()) = F(new Point { X = 1, Y = 2 });")]
    [InlineData("Shared.G(new Point { X = 1, Y = 2 });")]
    [InlineData("F(other.Number, new Point { X = 1, Y = 2 });")]
    [InlineData("F(number, new Point { X = number++, Y = 2 });")]
    [InlineData("F(number, new Point { X = number = 3, Y = 2 });")]
    [InlineData("F(counter, new Point { X = counter.Next(), Y = 2 });")]
    [InlineData("number += F(new Point { X = 1, Y = 2 });")]
    [InlineData("if (number > 0 && F(new Point { X = 1, Y = 2 }) > 0) { }")]
    [InlineData("while (F(new Point { X = 1, Y = 2 }) > 0) { }")]
    [InlineData("if (number > 0) F(new Point { X = 1, Y = 2 });")]
    [InlineData("System.Func<int> f = () => F(new Point { X = 1, Y = 2 });")]
    [InlineData("F(new() { X = 1, Y = 2 });")]
    public async Task GivenAnObjectInACall_WhenAFixCouldChangeWhatHappens_ThenThereIsNoFix(string statement)
    {
        var code = GetMethod(statement);
        var document = CodeFixTester.CreateDocument(code);
        var diagnostic = Assert.Single(await Tester.GetDiagnosticsAsync(document));

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), TestContext.Current.CancellationToken);
        await new ObjectArgumentCodeFixProvider().RegisterCodeFixesAsync(context);

        Assert.Empty(actions);
        Assert.Equal(code, await Tester.FixAllAsync(code));
    }

    private static string GetMethod(string statements)
    {
        return GetCode($"void M(int number, Base other, Point old, Counter counter)\n    {{\n        {statements}\n    }}");
    }

    private static string GetCode(string member)
    {
        return $"{Types.ReplaceLineEndings("\n")}class C : Base\n{{\n    {member}\n}}\n";
    }
}
