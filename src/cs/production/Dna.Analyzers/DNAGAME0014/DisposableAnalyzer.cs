// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DNAGAME0014;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DisposableAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.Create(
        "DNAGAME0014",
        "Games don't use IDisposable",
        "'{0}' is disposable, which only works with finally: name the method that frees it Destroy and call it yourself");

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

        context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
    }

    private static void AnalyzeType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (!GameCodeTypes.IsDeclaredByCode(type))
        {
            return;
        }

        if (IsDisposableInterface(type) || type.AllInterfaces.Any(IsDisposableInterface) || (type.IsRefLikeType && HasDisposeMethod(type)))
        {
            GameCodeReports.Report(context, type, Descriptor, type.Name);
        }
    }

    private static bool IsDisposableInterface(INamedTypeSymbol type)
    {
        var name = type.ToDisplayString();
        return name is "System.IDisposable" or "System.IAsyncDisposable";
    }

    private static bool HasDisposeMethod(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers("Dispose"))
        {
            if (member is IMethodSymbol { IsStatic: false, Parameters.Length: 0, DeclaredAccessibility: Accessibility.Public })
            {
                return true;
            }
        }

        return false;
    }
}
