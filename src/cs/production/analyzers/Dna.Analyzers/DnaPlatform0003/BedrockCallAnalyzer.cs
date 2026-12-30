// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaPlatform0003;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BedrockCallAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaPlatform0003";

    private const string Namespace = "bottlenoselabs.Dna.Framework";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Only the modules that wrap the operating system or a driver should use it",
        "'{0}' is the operating system's or a driver's: use a module that wraps it, such as Files or Display",
        "bottlenoselabs.Dna.Platform",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#platform-rules");

    private static readonly ImmutableHashSet<string> TypesForEveryone = ImmutableHashSet.Create(
        "Process",
        "TargetPlatform",
        "Utf16",
        "Utf8");

    private static readonly ImmutableHashSet<string> Assemblies = ImmutableHashSet.Create(
        "bottlenoselabs.Dna.Framework.Audio",
        "bottlenoselabs.Dna.Framework.Display",
        "bottlenoselabs.Dna.Framework.Errors",
        "bottlenoselabs.Dna.Framework.Files",
        "bottlenoselabs.Dna.Framework.Gpu",
        "bottlenoselabs.Dna.Framework.Network",
        "bottlenoselabs.Dna.Framework.Plugins",
        "bottlenoselabs.Dna.Framework.Threads",
        "bottlenoselabs.Dna.Tools");

    private static readonly ImmutableArray<string> Folders =
    [
        "/Dna.Framework.Memory/Cpu/",
        "/Dna.Framework.Memory/Pages/"
    ];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        var assembly = context.Compilation.Assembly;
        if (BedrockAssemblies.Contains(assembly) || BedrockAssemblies.IsTest(assembly) || Assemblies.Contains(assembly.Name))
        {
            return;
        }

        context.RegisterOperationAction(
            Analyze,
            OperationKind.Invocation,
            OperationKind.FieldReference,
            OperationKind.MethodReference,
            OperationKind.PropertyReference);
    }

    private static void Analyze(OperationAnalysisContext context)
    {
        var member = context.Operation is IInvocationOperation invocation
            ? invocation.TargetMethod
            : ((IMemberReferenceOperation)context.Operation).Member;
        var type = member.ContainingType;
        if (type == null || !IsBedrocks(type) || TypesForEveryone.Contains(type.Name))
        {
            return;
        }

        var path = context.Operation.Syntax.SyntaxTree.FilePath.Replace('\\', '/');
        if (!Folders.Any(folder => path.Contains(folder)))
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, context.Operation.Syntax.GetLocation(), $"{type.Name}.{member.Name}"));
        }
    }

    private static bool IsBedrocks(INamedTypeSymbol type)
    {
        return BedrockAssemblies.Contains(type.ContainingAssembly) && type.ContainingNamespace.ToDisplayString() == Namespace;
    }
}
