// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using bottlenoselabs.Dna.Analyzers.DnaGame0024;
using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0024;

public sealed class DrawJobAnalyzerTests
{
    private const string Usings = "using System; using bottlenoselabs.Dna.Framework; ";
    private const string EmptyDraw = " public void Draw(in DrawFrame frame) { } }";

    [Theory]
    [InlineData("World _a;", "World")]
    [InlineData("Entity _a;", "Entity")]
    [InlineData("EntityQuery _a;", "EntityQuery")]
    [InlineData("EntityTable _a;", "EntityTable")]
    [InlineData("public World A { get; init; }", "World")]
    [InlineData("ArrayFrozen<Entity> _a;", "Entity")]
    [InlineData("ArrayFrozen<T> _a; struct T { Entity _b; }", "T._b")]
    [InlineData("T _a; struct T { U _b; } struct U { int _c; World D { get; } }", "U.D")]
    [InlineData("S<int> _a; struct S<T> { Handle<S<S<T>>> _b; World _c; }", "S._c")]
    [InlineData("unsafe World* _a;", "World")]
    public async Task GivenADrawJobWithAFieldForEntities_WhenTheCodeIsAnalyzed_ThenTheFieldIsAnError(string fields, string type)
    {
        var diagnostic = Assert.Single(await RunAsync("struct Drawing : IDrawJob { " + fields + EmptyDraw));

        Assert.Equal("DnaGame0024", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains($"'Drawing' reaches entities through '{type}'", diagnostic.GetMessage(null), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("_ = C.World.IsAlive;", "C.World")]
    [InlineData("var world = C.World; _ = world.IsAlive; _ = world.IsAlive;", "C.World; _")]
    [InlineData("Span<World> worlds = stackalloc World[1];", "stackalloc World[1]")]
    [InlineData("_ = WorldList.Count;", "WorldList.Count")]
    [InlineData("Inner(); static void Inner() { _ = WorldList.Count; }", "WorldList.Count")]
    [InlineData("C.InAFunction();", "WorldList.Count + 1")]
    [InlineData("C.Twice();", "WorldList.Count + 1")]
    [InlineData("C.Generic<int>();", "WorldList.Count + 2")]
    [InlineData("_ = C.Property;", "WorldList.Count + 3")]
    [InlineData("C.Written = 1;", "WorldList.Count + 6")]
    [InlineData("C.Both += 1;", "WorldList.Count + 7")]
    [InlineData("C.Both++;", "WorldList.Count + 7")]
    [InlineData("C.InAPart();", "WorldList.Count + 8")]
    [InlineData("_ = new D(1);", "WorldList.Count + 4")]
    [InlineData("C.InANamespace();", "WorldList.Count + 5")]
    [InlineData("unsafe { delegate*<void> f = &C.InAFunction; f(); }", "WorldList.Count + 1")]
    public async Task GivenADrawJobWhoseCodeUsesEntities_WhenTheCodeIsAnalyzed_ThenTheFirstUseIsAnError(string draw, string use)
    {
        const string Functions = """
             static partial class C
             {
                 public static World World;
                 public static int Written { get => 1; set => _ = WorldList.Count + 6; }
                 public static int Both { get => 1; set => _ = WorldList.Count + 7; }
                 public static partial void InAPart();
                 public static partial void InAPart() { _ = WorldList.Count + 8; }
                 public static int Property => WorldList.Count + 3;
                 public static void InAFunction() { _ = WorldList.Count + 1; }
                 public static void Twice() { InAFunction(); Twice(); }
                 public static void InANamespace() { N.E.Count(); }
                 public static void Generic<T>() { _ = WorldList.Count + 2; }
             }
             struct D { public D(int a) { _ = WorldList.Count + 4 + a; } }
             namespace N { static class E { public static void Count() { _ = WorldList.Count + 5; } } }
            """;
        var code = Usings + "struct Drawing : IDrawJob { public void Draw(in DrawFrame frame) { " + draw + " } }" + Functions;

        var diagnostic = Assert.Single(await AnalyzerRunner.RunAsync(new DrawJobAnalyzer(), code));

        Assert.StartsWith(use, code[diagnostic.Location.SourceSpan.Start..], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("struct Drawing : IDrawJob { ArrayFrozen<Vector3> _positions; GpuRenderPipeline _pipeline; public void Draw(in DrawFrame frame) { _ = frame.Commands; } }")]
    [InlineData("struct Drawing : IDrawJob { static World s_world;" + EmptyDraw)]
    [InlineData("struct Drawing : IDrawJob { S _a;" + EmptyDraw + " struct S { static World s_world; }")]
    [InlineData("struct Drawing : IDrawJob { public void Draw(in DrawFrame frame) { } public void Update() { _ = WorldList.Count; } }")]
    [InlineData("struct Drawing : IDrawJob { public void Draw(in DrawFrame frame) { _ = C.State.Score; } } struct State { public World World; public int Score; } static class C { public static State State; }")]
    [InlineData("struct Update : IJob { World _world; public void Execute() { _ = _world.IsAlive; } } struct Drawing : IDrawJob {" + EmptyDraw)]
    [InlineData("struct Drawing : IDrawJob { public void Draw(in DrawFrame frame) { _ = C.Value; } } static class C { public static int Value { get => 1; set => _ = WorldList.Count; } }")]
    [InlineData("struct Drawing : IDrawJob { public void Draw(in DrawFrame frame) { var a = 1; a += C.Value; } } static class C { public static int Value { get => 1; set => _ = WorldList.Count; } }")]
    [InlineData("struct Drawing : IDrawJob { public void Draw(in DrawFrame frame) { C.Value = 1; } } static class C { public static int Value { get => WorldList.Count; set { } } }")]
    [InlineData("struct Drawing : IDrawJob { public void Draw(in DrawFrame frame) { _ = World.MaximumComponentCount; } }")]
    [InlineData("struct Drawing : IDrawJob { S<int> _a;" + EmptyDraw + " struct S<T> { Handle<S<S<T>>> _b; }")]
    [InlineData("interface IDrawJob { } struct Drawing : IDrawJob { World _world; }")]
    [InlineData("struct Drawing : IDrawJob { World _world; public void Draw(in DrawFrame frame) { } public struct World { } }")]
    public async Task GivenADrawJobThatUsesNoEntities_WhenTheCodeIsAnalyzed_ThenThereIsNoError(string code)
    {
        Assert.Empty(await RunAsync(code));
    }

    [Theory]
    [InlineData("namespace N { struct Drawing : IDrawJob { World _world;" + EmptyDraw + " }")]
    [InlineData("static class C { struct Drawing : IDrawJob { World _world;" + EmptyDraw + " }")]
    [InlineData("partial struct Drawing : IDrawJob { public partial void Draw(in DrawFrame frame); } partial struct Drawing { public partial void Draw(in DrawFrame frame) { _ = WorldList.Count; } }")]
    [InlineData("struct Drawing<T> : IDrawJob { public void Draw(in DrawFrame frame) { _ = WorldList.Count; } }")]
    [InlineData("struct Drawing : IDrawJob { void IDrawJob.Draw(in DrawFrame frame) { _ = WorldList.Count; } }")]
    public async Task GivenAnyKindOfDrawJobThatUsesEntities_WhenTheCodeIsAnalyzed_ThenItIsAnError(string code)
    {
        _ = Assert.Single(await RunAsync(code));
    }

    [Fact]
    public async Task GivenTwoDrawJobsThatCallAFunctionThatUsesEntities_WhenTheCodeIsAnalyzed_ThenItsUseIsAnErrorForEach()
    {
        const string Draw = " : IDrawJob { public void Draw(in DrawFrame frame) { C.Count(); } } ";

        var diagnostics = await RunAsync("struct A" + Draw + "struct B" + Draw + "static class C { public static void Count() { _ = WorldList.Count; } }");

        Assert.Equal(["'A'", "'B'"], diagnostics.Select(static x => x.GetMessage(null).Split(' ')[3]).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task GivenAFieldForEntities_WhenTheCodeIsAnalyzed_ThenItsUsesAreNotErrorsToo()
    {
        var diagnostic = Assert.Single(await RunAsync("struct Drawing : IDrawJob { World _world; public void Draw(in DrawFrame frame) { _ = _world.IsAlive; } }"));

        Assert.Equal("The draw job 'Drawing' reaches entities through 'World', and the next update changes them while it draws: give it a copy without them, in the frame's memory", diagnostic.GetMessage(null));
    }

    [Fact]
    public void WhenTheAnalyzersTypeNamesAreRead_ThenTheyAreDnaFrameworks()
    {
        Type[] types = [typeof(World), typeof(WorldList), typeof(Entity), typeof(EntityQuery), typeof(EntityTable)];

        Assert.Equal(types.Select(static x => x.FullName), DrawJobAnalyzer.EntityTypeNames);
        Assert.Equal(DrawJobAnalyzer.InterfaceName, typeof(IDrawJob).FullName);
    }

    private static Task<ImmutableArray<Diagnostic>> RunAsync(string code)
    {
        return AnalyzerRunner.RunAsync(new DrawJobAnalyzer(), Usings + code);
    }
}
