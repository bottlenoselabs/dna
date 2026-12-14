// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0013;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FinallyAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.Create(
        "DnaGame0013",
        "Games don't use finally",
        "'{0}' runs code in a finally block, which compilers without exceptions don't have: clean up in plain code before each return");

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

        context.RegisterSyntaxNodeAction(
            AnalyzeNode,
            SyntaxKind.FinallyClause,
            SyntaxKind.UsingStatement,
            SyntaxKind.LocalDeclarationStatement,
            SyntaxKind.LockStatement,
            SyntaxKind.ForEachStatement,
            SyntaxKind.ForEachVariableStatement);
    }

    private static void AnalyzeNode(SyntaxNodeAnalysisContext context)
    {
        var keyword = context.Node switch
        {
            FinallyClauseSyntax x => x.FinallyKeyword,
            UsingStatementSyntax x => x.UsingKeyword,
            LocalDeclarationStatementSyntax x => x.UsingKeyword,
            LockStatementSyntax x => x.LockKeyword,
            CommonForEachStatementSyntax x when HasDisposeMethod(context, x) => x.ForEachKeyword,
            _ => default
        };

        if (keyword == default)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Descriptor, keyword.GetLocation(), keyword.ValueText));
    }

    private static bool HasDisposeMethod(
        SyntaxNodeAnalysisContext context,
        CommonForEachStatementSyntax statement)
    {
        var collectionType = context.SemanticModel.GetTypeInfo(statement.Expression, context.CancellationToken).Type;
        if (collectionType is IArrayTypeSymbol || collectionType?.SpecialType == SpecialType.System_String || IsSpan(collectionType))
        {
            return false;
        }

        var info = context.SemanticModel.GetForEachStatementInfo(statement);
        var enumeratorType = info.GetEnumeratorMethod?.ReturnType;
        if (enumeratorType == null)
        {
            return false;
        }

        if (enumeratorType.TypeKind == TypeKind.Interface || enumeratorType is { TypeKind: TypeKind.Class, IsSealed: false })
        {
            return true;
        }

        return enumeratorType.AllInterfaces.Any(x => x.SpecialType == SpecialType.System_IDisposable) ||
            (enumeratorType.IsRefLikeType && enumeratorType.GetMembers("Dispose").OfType<IMethodSymbol>().Any(x => x is { IsStatic: false, Parameters.Length: 0 }));
    }

    private static bool IsSpan(ITypeSymbol? type)
    {
        return type is INamedTypeSymbol
        {
            Name: "Span" or "ReadOnlySpan",
            Arity: 1,
            ContainingType: null,
            ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true }
        };
    }
}
