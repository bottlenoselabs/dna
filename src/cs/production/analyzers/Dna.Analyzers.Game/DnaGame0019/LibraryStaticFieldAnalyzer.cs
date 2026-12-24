// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0019;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LibraryStaticFieldAnalyzer : DiagnosticAnalyzer
{
    public static readonly ImmutableArray<string> InterfaceNames =
    [
        "bottlenoselabs.Dna.Framework.IPlugin",
        "bottlenoselabs.Dna.Framework.ISystem",
        "bottlenoselabs.Dna.Framework.IParallelSystem"
    ];

    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.Create(
        "DnaGame0019",
        "Plugins and systems keep no state in static fields",
        "The static field '{0}' can change, and the game and each build of a library have their own: keep it in a component, a singleton or the plugin's state");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        var interfaces = InterfaceNames
            .Select(context.Compilation.GetTypeByMetadataName)
            .OfType<INamedTypeSymbol>()
            .ToImmutableArray();
        if (!interfaces.IsEmpty && HasTypeWithAny(context.Compilation.Assembly.GlobalNamespace, interfaces))
        {
            context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
        }
    }

    private static bool HasTypeWithAny(INamespaceOrTypeSymbol container, ImmutableArray<INamedTypeSymbol> interfaces)
    {
        foreach (var member in container.GetMembers())
        {
            if (member is INamedTypeSymbol { TypeKind: not TypeKind.Interface } type && type.AllInterfaces.Any(x => interfaces.Contains(x, SymbolEqualityComparer.Default)))
            {
                return true;
            }

            if (member is INamespaceOrTypeSymbol inner && HasTypeWithAny(inner, interfaces))
            {
                return true;
            }
        }

        return false;
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        foreach (var field in GameCodeStaticFields.Get((INamedTypeSymbol)context.Symbol))
        {
            if (!field.IsReadOnly)
            {
                var declared = GameCodeStaticFields.GetDeclared(field);
                GameCodeReports.Report(context, declared, Descriptor, declared.Name);
            }
        }
    }
}
