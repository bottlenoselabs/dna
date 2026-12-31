// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using bottlenoselabs.Dna.Analyzers.DnaGame0001;
using bottlenoselabs.Dna.Analyzers.DnaGame0002;
using bottlenoselabs.Dna.Analyzers.DnaGame0003;
using bottlenoselabs.Dna.Analyzers.DnaGame0004;
using bottlenoselabs.Dna.Analyzers.DnaGame0005;
using bottlenoselabs.Dna.Analyzers.DnaGame0006;
using bottlenoselabs.Dna.Analyzers.DnaGame0007;
using bottlenoselabs.Dna.Analyzers.DnaGame0008;
using bottlenoselabs.Dna.Analyzers.DnaGame0009;
using bottlenoselabs.Dna.Analyzers.DnaGame0010;
using bottlenoselabs.Dna.Analyzers.DnaGame0011;
using bottlenoselabs.Dna.Analyzers.DnaGame0012;
using bottlenoselabs.Dna.Analyzers.DnaGame0013;
using bottlenoselabs.Dna.Analyzers.DnaGame0014;
using bottlenoselabs.Dna.Analyzers.DnaGame0015;
using bottlenoselabs.Dna.Analyzers.DnaGame0016;
using bottlenoselabs.Dna.Analyzers.DnaGame0017;
using bottlenoselabs.Dna.Analyzers.DnaGame0018;
using bottlenoselabs.Dna.Analyzers.DnaGame0019;
using bottlenoselabs.Dna.Analyzers.DnaGame0020;
using bottlenoselabs.Dna.Analyzers.DnaGame0023;
using bottlenoselabs.Dna.Analyzers.DnaGame0024;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.Tests;

internal static class GameCodeAnalyzers
{
    public static ImmutableArray<DiagnosticAnalyzer> All =>
    [
        new ClassAnalyzer(),
        new ObjectAnalyzer(),
        new StringAnalyzer(),
        new ArrayAnalyzer(),
        new CollectionAnalyzer(),
        new LinqAnalyzer(),
        new DelegateAnalyzer(),
        new BoxingAnalyzer(),
        new StateMachineAnalyzer(),
        new ThrowAnalyzer(),
        new NewAnalyzer(),
        new LargeCopyAnalyzer(),
        new FinallyAnalyzer(),
        new DisposableAnalyzer(),
        new ObjectEqualityAnalyzer(),
        new MathFunctionAnalyzer(),
        new NumericsAnalyzer(),
        new LargeStaticFieldAnalyzer(),
        new LibraryStaticFieldAnalyzer(),
        new EndsRefAnalyzer(),
        new RandomNumberAnalyzer(),
        new DrawJobAnalyzer()
    ];
}
