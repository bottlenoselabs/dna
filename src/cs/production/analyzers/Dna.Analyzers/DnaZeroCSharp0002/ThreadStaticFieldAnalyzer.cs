// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaZeroCSharp0002;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ThreadStaticFieldAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaZeroCSharp0002";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "A [ThreadStatic] field should only be used in a function that isn't inlined",
        "'{0}' is [ThreadStatic], and Zero C# can keep using the old thread's field after a fiber moves to another thread: use it in a small function that never waits for a job or returns a ref to it, marked [MethodImpl(MethodImplOptions.NoInlining)]",
        "bottlenoselabs.Dna.ZeroCSharp",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#zero-c-rules");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var threadStatic = start.Compilation.GetTypeByMetadataName("System.ThreadStaticAttribute");
            if (threadStatic != null)
            {
                start.RegisterOperationAction(operation => Analyze(operation, threadStatic), OperationKind.FieldReference);
            }
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol threadStatic)
    {
        var field = ((IFieldReferenceOperation)context.Operation).Field;
        if (!field.IsStatic || !IsThreadStatic(field, threadStatic) || context.Operation.Parent is INameOfOperation)
        {
            return;
        }

        var function = FindFunction(context.Operation) ?? context.ContainingSymbol as IMethodSymbol;
        if (function != null && (function.MethodImplementationFlags & MethodImplAttributes.NoInlining) != 0 && !IsReturnedByRef(context.Operation, function))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Descriptor, context.Operation.Syntax.GetLocation(), field.Name));
    }

    private static bool IsThreadStatic(IFieldSymbol field, INamedTypeSymbol threadStatic)
    {
        var attributes = field.OriginalDefinition.GetAttributes();
        return attributes.Any(x => SymbolEqualityComparer.Default.Equals(x.AttributeClass, threadStatic));
    }

    private static bool IsReturnedByRef(IOperation operation, IMethodSymbol function)
    {
        if (function.RefKind == RefKind.None)
        {
            return false;
        }

        var parent = operation.Parent;
        while (parent is IFieldReferenceOperation)
        {
            parent = parent.Parent;
        }

        return parent is IReturnOperation;
    }

    private static IMethodSymbol? FindFunction(IOperation operation)
    {
        for (var parent = operation.Parent; parent != null; parent = parent.Parent)
        {
            switch (parent)
            {
                case ILocalFunctionOperation localFunction:
                    return localFunction.Symbol;
                case IAnonymousFunctionOperation lambda:
                    return lambda.Symbol;
                default:
                    break;
            }
        }

        return null;
    }
}
