// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0023;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RandomNumberAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.Create(
        "DnaGame0023",
        "Games don't use .NET's random numbers",
        "'{0}' can give something else when a game is replayed: use RandomGenerator, from bottlenoselabs.Dna.Framework");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var method = ((IInvocationOperation)context.Operation).TargetMethod;
        if (IsRandom(method))
        {
            GameCodeReports.Report(context, context.Operation.Syntax, Descriptor, $"{method.ContainingType.Name}.{method.Name}");
        }
    }

    private static bool IsRandom(IMethodSymbol method)
    {
        return method.ContainingType.ToDisplayString() switch
        {
            "System.Random" or "System.Security.Cryptography.RandomNumberGenerator" => true,
            "System.Guid" => method.Name is "NewGuid" or "CreateVersion7",
            _ => false
        };
    }
}
