// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0017;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NumericsAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.Create(
        "DnaGame0017",
        "Games use DNA's vectors and matrices",
        "'{0}' is from System.Numerics, whose results differ between .NET and Zero C#: use DNA's, from bottlenoselabs.Dna.Framework");

    private static readonly ImmutableHashSet<string> Names = ImmutableHashSet.Create(
        "Vector",
        "Vector2",
        "Vector3",
        "Vector4",
        "Quaternion",
        "Plane",
        "Matrix3x2",
        "Matrix4x4");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public static bool IsFound(ITypeSymbol type)
    {
        return type.ContainingNamespace?.ToDisplayString() == "System.Numerics" && Names.Contains(type.Name);
    }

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

        GameCodeTypeUses.Register(context, Descriptor, isNamingType: true);
    }
}
