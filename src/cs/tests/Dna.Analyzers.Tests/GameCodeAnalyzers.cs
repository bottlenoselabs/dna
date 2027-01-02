// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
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
