// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Analyzers.DnaPlatform0001;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PlatformFileAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DnaPlatform0001";

    private const string SupportedOSPlatformName = "System.Runtime.Versioning.SupportedOSPlatformAttribute";

    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Code in a platform's file should say which platform it's for",
        "'{0}' is in a file for {1}, so it needs {2}",
        "bottlenoselabs.Dna.Platform",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#platform-rules");

    private static readonly ImmutableArray<(string Suffix, string Name, ImmutableArray<string> Platforms)> PlatformFiles =
    [
        (".Browser.cs", "a browser", ["browser"]),
        (".Linux.cs", "Linux", ["linux"]),
        (".MacOS.cs", "macOS", ["macos"]),
        (".Windows.cs", "Windows", ["windows"]),
        (".Unix.cs", "Linux, macOS and a browser", ["linux", "macos", "browser"])
    ];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(
            Analyze,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.PropertyDeclaration,
            SyntaxKind.ConstructorDeclaration);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var filePath = context.Node.SyntaxTree.FilePath;
        foreach (var platformFile in PlatformFiles)
        {
            if (filePath.EndsWith(platformFile.Suffix, StringComparison.Ordinal))
            {
                Check(context, platformFile.Name, platformFile.Platforms);
                return;
            }
        }
    }

    private static void Check(
        SyntaxNodeAnalysisContext context,
        string platformName,
        ImmutableArray<string> platforms)
    {
        var member = context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
        if (member == null || IsMarked(member, platforms))
        {
            return;
        }

        var attributes = string.Join(" and ", platforms.Select(platform => $"[SupportedOSPlatform(\"{platform}\")]"));
        var name = member is IMethodSymbol { MethodKind: MethodKind.Constructor } ? member.ContainingType.Name : member.Name;
        context.ReportDiagnostic(Diagnostic.Create(Descriptor, GetNameLocation(context.Node), name, platformName, attributes));
    }

    private static bool IsMarked(ISymbol member, ImmutableArray<string> platforms)
    {
        for (var symbol = member; symbol != null; symbol = symbol.ContainingType)
        {
            var marked = GetPlatforms(symbol);
            if (marked.Count > 0)
            {
                return marked.IsSubsetOf(platforms);
            }
        }

        return false;
    }

    private static HashSet<string> GetPlatforms(ISymbol symbol)
    {
        var platforms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == SupportedOSPlatformName &&
                attribute.ConstructorArguments.Length == 1 &&
                attribute.ConstructorArguments[0].Value is string platform)
            {
                platforms.Add(GetPlatformName(platform));
            }
        }

        return platforms;
    }

    private static string GetPlatformName(string platform)
    {
        var name = platform.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.');
        return string.Equals(name, "osx", StringComparison.OrdinalIgnoreCase) ? "macos" : name;
    }

    private static Location GetNameLocation(SyntaxNode node)
    {
        return node switch
        {
            MethodDeclarationSyntax method => method.Identifier.GetLocation(),
            PropertyDeclarationSyntax property => property.Identifier.GetLocation(),
            ConstructorDeclarationSyntax constructor => constructor.Identifier.GetLocation(),
            _ => node.GetLocation()
        };
    }
}
