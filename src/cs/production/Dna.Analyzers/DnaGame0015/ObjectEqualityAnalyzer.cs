// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0015;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ObjectEqualityAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.Create(
        "DnaGame0015",
        "Games don't compare or hash with object's methods",
        "'{0}' boxes a struct that doesn't override object's methods: compare with == or IEquatable<T>, and hash with IHashKey<T>");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        if (!GameCodeOptions.IsEnabled(context.Options))
        {
            return;
        }

        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        if (IsObjectEquality(method) || method.ContainingType.ToDisplayString() == "System.HashCode")
        {
            GameCodeReports.Report(context, invocation.Syntax, Descriptor, $"{method.ContainingType.Name}.{method.Name}");
        }
    }

    private static bool IsObjectEquality(IMethodSymbol method)
    {
        var original = method;
        while (original.OverriddenMethod is { } overridden)
        {
            original = overridden;
        }

        return original.ContainingType.SpecialType == SpecialType.System_Object && original.Name is "Equals" or "GetHashCode";
    }
}
