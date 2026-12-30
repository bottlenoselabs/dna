// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0016;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MathFunctionAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.Create(
        "DnaGame0016",
        "Games don't use math functions whose results can differ",
        "'{0}' can give a different result on another computer: use Maths, from bottlenoselabs.Dna.Framework");

    private static readonly ImmutableHashSet<string> Types = ImmutableHashSet.Create(
        "System.Math",
        "System.MathF",
        "System.Half");

    private static readonly ImmutableHashSet<string> Names = ImmutableHashSet.Create(
        "Sin",
        "Cos",
        "Tan",
        "SinCos",
        "SinPi",
        "CosPi",
        "TanPi",
        "SinCosPi",
        "Asin",
        "Acos",
        "Atan",
        "Atan2",
        "AsinPi",
        "AcosPi",
        "AtanPi",
        "Atan2Pi",
        "Sinh",
        "Cosh",
        "Tanh",
        "Asinh",
        "Acosh",
        "Atanh",
        "Exp",
        "Exp2",
        "Exp10",
        "ExpM1",
        "Exp2M1",
        "Exp10M1",
        "Log",
        "Log2",
        "Log10",
        "LogP1",
        "Log2P1",
        "Log10P1",
        "Pow",
        "Cbrt",
        "RootN",
        "Lerp",
        "MinNative",
        "MaxNative",
        "ClampNative",
        "ConvertToIntegerNative",
        "MultiplyAddEstimate",
        "ReciprocalEstimate",
        "ReciprocalSqrtEstimate");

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
        var type = method.ContainingType;
        var isMathType = type.SpecialType is SpecialType.System_Single or SpecialType.System_Double || Types.Contains(type.ToDisplayString());
        if (Names.Contains(method.Name) && isMathType)
        {
            GameCodeReports.Report(context, context.Operation.Syntax, Descriptor, $"{type.Name}.{method.Name}");
        }
    }
}
