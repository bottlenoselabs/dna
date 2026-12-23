// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0019;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PluginStaticFieldAnalyzer : DiagnosticAnalyzer
{
    public const string PluginInterfaceName = "bottlenoselabs.Dna.Framework.IPlugin";

    public static readonly DiagnosticDescriptor Descriptor = GameCodeDescriptors.Create(
        "DnaGame0019",
        "Plugins keep their state in StateType's struct",
        "The static field '{0}' can change, and a plugin's new build doesn't get its value: keep it in the plugin's state");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        if (GameCodeOptions.IsEnabled(context.Options) &&
            context.Compilation.GetTypeByMetadataName(PluginInterfaceName) is { } pluginInterface &&
            HasPlugin(context.Compilation.Assembly.GlobalNamespace, pluginInterface))
        {
            context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
        }
    }

    private static bool HasPlugin(INamespaceOrTypeSymbol container, INamedTypeSymbol pluginInterface)
    {
        foreach (var member in container.GetMembers())
        {
            if (member is INamedTypeSymbol { TypeKind: not TypeKind.Interface } type && type.AllInterfaces.Contains(pluginInterface, SymbolEqualityComparer.Default))
            {
                return true;
            }

            if (member is INamespaceOrTypeSymbol inner && HasPlugin(inner, pluginInterface))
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
