// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace bottlenoselabs.Dna.Framework.Generators;

internal static class TypeLayout
{
    private const string BlockName = "bottlenoselabs.Dna.Framework.MemoryBlock";

    public static string Write(
        ITypeSymbol type,
        Compilation compilation,
        bool hasConstants)
    {
        var layout = new StringBuilder();
        Append(
            type,
            layout,
            compilation,
            hasConstants,
            new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default));
        return layout.ToString();
    }

    private static void Append(
        ITypeSymbol type,
        StringBuilder layout,
        Compilation compilation,
        bool hasConstants,
        HashSet<ITypeSymbol> known)
    {
        if (type is IPointerTypeSymbol pointer)
        {
            Append(
                pointer.PointedAtType,
                layout,
                compilation,
                hasConstants,
                known);
            return;
        }

        if (type is not INamedTypeSymbol named || type.SpecialType != SpecialType.None || !known.Add(type))
        {
            return;
        }

        if (named.EnumUnderlyingType != null)
        {
            layout.Append(named.EnumUnderlyingType).Append(';');
        }

        foreach (var argument in named.TypeArguments)
        {
            Append(
                argument,
                layout,
                compilation,
                hasConstants,
                known);
        }

        foreach (var attribute in type.GetAttributes())
        {
            layout.Append(attribute).Append(';');
        }

        var fields = type.GetMembers().OfType<IFieldSymbol>();
        foreach (var field in fields)
        {
            if (field.IsConst)
            {
                if (hasConstants || type.TypeKind == TypeKind.Enum)
                {
                    layout.Append(field.Name).Append('=').Append(Convert.ToString(field.ConstantValue, CultureInfo.InvariantCulture)).Append(';');
                }
            }
            else if (!field.IsStatic)
            {
                layout.Append(field.Name).Append(':').Append(field.Type.ToDisplayString()).Append(';');
                Append(
                    field.Type,
                    layout,
                    compilation,
                    hasConstants,
                    known);
            }
        }

        var insideTypes = GetCapturedTypes(named).Concat(GetBlockTypes(named, compilation));
        if (ArrayFixedItems.Get(named) is { } items)
        {
            insideTypes = insideTypes.Append(items.Type);
        }

        foreach (var insideType in insideTypes)
        {
            layout.Append(insideType.ToDisplayString()).Append(';');
            Append(
                insideType,
                layout,
                compilation,
                hasConstants,
                known);
        }
    }

    private static IEnumerable<ITypeSymbol> GetCapturedTypes(INamedTypeSymbol type)
    {
        return type.InstanceConstructors
            .Where(static constructor => constructor.DeclaringSyntaxReferences.Any(static x => x.GetSyntax() is TypeDeclarationSyntax))
            .SelectMany(static constructor => constructor.Parameters)
            .Select(static parameter => parameter.Type);
    }

    private static IEnumerable<ITypeSymbol> GetBlockTypes(INamedTypeSymbol type, Compilation compilation)
    {
        if (!type.GetMembers().OfType<IFieldSymbol>().Any(static field => !field.IsStatic && field.Type.ToDisplayString() == BlockName))
        {
            return [];
        }

        return type.DeclaringSyntaxReferences
            .Where(x => compilation.ContainsSyntaxTree(x.SyntaxTree))
            .SelectMany(static x => x.GetSyntax().DescendantNodes().OfType<InvocationExpressionSyntax>())
            .Select(call => compilation.GetSemanticModel(call.SyntaxTree).GetSymbolInfo(call).Symbol)
            .OfType<IMethodSymbol>()
            .Where(static method => method.Name == "AsSpan" && method.TypeArguments.Length == 1 && method.ContainingType.ToDisplayString() == BlockName)
            .Select(static method => method.TypeArguments[0])
            .Distinct<ITypeSymbol>(SymbolEqualityComparer.Default)
            .OrderBy(static x => x.ToDisplayString(), StringComparer.Ordinal);
    }
}
