// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0020;

internal static class RefSymbols
{
    private const string Framework = "bottlenoselabs.Dna.Framework";
    private const string Runtime = "bottlenoselabs.Dna.Runtime";

    public static bool IsMarked(ISymbol symbol)
    {
        return HasAttribute(symbol, $"{Runtime}.EndsRefAttribute");
    }

    public static bool IsUnscoped(ISymbol symbol)
    {
        return HasAttribute(symbol, "System.Diagnostics.CodeAnalysis.UnscopedRefAttribute");
    }

    public static bool IsEntities(ITypeSymbol? type)
    {
        return type is { Name: "World" or "WorldState" or "Entity" or "EntityTable" } && IsIn(type, Framework);
    }

    public static bool IsSystem(ITypeSymbol? type)
    {
        return type != null && type.AllInterfaces.Any(static x => x.Name is "ISystem" or "IParallelSystem" && IsIn(x, Framework));
    }

    public static bool IsRunByDna(ITypeSymbol type)
    {
        return IsSystem(type) || type.AllInterfaces.Any(static x => x.Name == "IPlugin" && IsIn(x, Framework));
    }

    public static bool IsStack(ITypeSymbol? type)
    {
        return type is { Name: "MemoryStack" } && IsIn(type, Runtime);
    }

    public static bool IsCollection(ITypeSymbol? type)
    {
        return type != null && type.GetMembers().Any(IsMarked);
    }

    public static bool IsVisible(ISymbol symbol)
    {
        return symbol is INamespaceSymbol || (symbol.DeclaredAccessibility == Accessibility.Public && IsVisible(symbol.ContainingSymbol));
    }

    public static bool IsGivenByRef(ISymbol? symbol)
    {
        return symbol is INamedTypeSymbol or IParameterSymbol { RefKind: not (RefKind.None or RefKind.Out) } or IParameterSymbol { Type.IsRefLikeType: true };
    }

    public static IEnumerable<Place> GetEndedByMarks(IMethodSymbol function)
    {
        var ended = function.Parameters.Where(IsMarked).Select(GetEndedByParameter);
        return IsMarked(function) ? ended.Concat(GetEndedByFunction(function)) : ended;
    }

    private static IEnumerable<Place> GetEndedByFunction(IMethodSymbol function)
    {
        if (function.IsExtensionMethod)
        {
            return [GetEndedByParameter(function.Parameters[0])];
        }

        var type = function.ContainingType;
        if (function.IsStatic || IsEntities(type.ExtensionParameter?.Type ?? type))
        {
            var isEndOfWorld = function.Name == "Destroy" && type.Name == "World";
            return isEndOfWorld ? [Place.Entities, Place.Singletons] : [Place.Entities];
        }

        var hasEntities = type.GetMembers().Any(static x => x is IFieldSymbol field && IsEntities(field.Type));
        return hasEntities ? [Place.OfThis(type), Place.Entities] : [Place.OfThis(type)];
    }

    private static Place GetEndedByParameter(IParameterSymbol parameter)
    {
        return IsEntities(parameter.Type) ? Place.Entities : new Place(parameter);
    }

    private static bool HasAttribute(ISymbol symbol, string name)
    {
        return symbol.GetAttributes().Any(x => x.AttributeClass?.ToDisplayString() == name);
    }

    private static bool IsIn(ISymbol symbol, string name)
    {
        return symbol.ContainingNamespace.ToDisplayString() == name;
    }
}
