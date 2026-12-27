// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using System.Reflection.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaZeroCSharp0001;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ReturnedFunctionPointerAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaZeroCSharp0001";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "A method shouldn't return a function pointer",
        "'{0}' returns a function pointer, and Zero C# can run '{0}' twice when the function is called: call the function in '{0}' instead",
        "bottlenoselabs.Dna.ZeroCSharp",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#zero-c-rules");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.MethodDeclaration, SyntaxKind.LocalFunctionStatement);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken) is not IMethodSymbol method)
        {
            return;
        }

        if (method.ReturnType is IFunctionPointerTypeSymbol { Signature.CallingConvention: SignatureCallingConvention.Default })
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, method.Locations[0], method.Name));
        }
    }
}
