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
        "Games don't use the C library's math functions",
        "'{0}' uses the operating system's C library, so its result can differ on each platform: use Maths, from bottlenoselabs.Dna.Framework");

    private static readonly ImmutableHashSet<string> Types = ImmutableHashSet.Create(
        "System.Math",
        "System.MathF",
        "System.Half");

    private static readonly ImmutableHashSet<string> NumericsNames = ImmutableHashSet.Create(
        "Matrix3x2.CreateRotation",
        "Matrix4x4.CreateRotationX",
        "Matrix4x4.CreateRotationY",
        "Matrix4x4.CreateRotationZ",
        "Matrix4x4.CreateFromAxisAngle",
        "Matrix4x4.CreateFromYawPitchRoll",
        "Matrix4x4.CreatePerspectiveFieldOfView",
        "Matrix4x4.CreatePerspectiveFieldOfViewLeftHanded",
        "Quaternion.CreateFromAxisAngle",
        "Quaternion.CreateFromYawPitchRoll",
        "Quaternion.Slerp");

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
        "RootN");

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
        var method = ((IInvocationOperation)context.Operation).TargetMethod;
        var type = method.ContainingType;
        var isMathType = type.SpecialType is SpecialType.System_Single or SpecialType.System_Double || Types.Contains(type.ToDisplayString());
        var isNumerics = type.ContainingNamespace.ToDisplayString() == "System.Numerics" && NumericsNames.Contains($"{type.Name}.{method.Name}");
        if ((Names.Contains(method.Name) && isMathType) || isNumerics)
        {
            GameCodeReports.Report(context, context.Operation.Syntax, Descriptor, $"{type.Name}.{method.Name}");
        }
    }
}
