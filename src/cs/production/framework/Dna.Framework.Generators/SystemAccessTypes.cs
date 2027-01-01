// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework.Generators;

internal static class SystemAccessTypes
{
    public const string FrameworkAssemblyPrefix = "bottlenoselabs.Dna.Framework.";

    private const string FrameworkNamespace = "bottlenoselabs.Dna.Framework";
    private const int DeepestField = 16;

    private static readonly HashSet<string> AssembliesBelowEntities =
    [
        FrameworkAssemblyPrefix + "Checks",
        FrameworkAssemblyPrefix + "Collections",
        FrameworkAssemblyPrefix + "Colors",
        FrameworkAssemblyPrefix + "Errors",
        FrameworkAssemblyPrefix + "Logs",
        FrameworkAssemblyPrefix + "Maths",
        FrameworkAssemblyPrefix + "Memory",
        FrameworkAssemblyPrefix + "Spans",
        FrameworkAssemblyPrefix + "Strings",
        FrameworkAssemblyPrefix + "Text"
    ];

    public static bool IsOfFramework(ITypeSymbol? type, string name)
    {
        return type != null && type.Name == name && type.ContainingNamespace?.ToDisplayString() == FrameworkNamespace;
    }

    public static bool HasMemory(ITypeSymbol type)
    {
        return HasField(type, static x => x.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer || x is { IsReferenceType: true, SpecialType: not SpecialType.System_String } || x.IsRefLikeType, 0);
    }

    public static bool HasItemsInline(ITypeSymbol type)
    {
        return HasField(type, static x => IsOfFramework(x, "ArrayBoundedInline") || IsOfFramework(x, "QueueBoundedInline"), 0);
    }

    public static bool IsBelowEntities(IAssemblySymbol? assembly)
    {
        if (assembly == null)
        {
            return false;
        }

        var isOfDotNet = assembly.Identity.IsStrongName && (assembly.Name == "System" || assembly.Name.StartsWith("System.", StringComparison.Ordinal));
        var isCoreLibrary = assembly.GetTypeByMetadataName("System.Object") != null;
        return isOfDotNet || isCoreLibrary || AssembliesBelowEntities.Contains(assembly.Name);
    }

    public static bool UsesOnlyArguments(INamedTypeSymbol type)
    {
        return type.GetAttributes().Any(static attribute => IsOfFramework(attribute.AttributeClass, "UsesOnlyArgumentsAttribute"));
    }

    public static bool IsUnsafe(INamedTypeSymbol type)
    {
        return type.Name is "Unsafe" or "MemoryMarshal" or "Marshal" or "CollectionsMarshal";
    }

    public static bool IsArrayFixed(ITypeSymbol? type)
    {
        return type is INamedTypeSymbol named && ArrayFixedItems.Get(named) != null;
    }

    public static bool IsEntityType(ITypeSymbol type)
    {
        return type.Name is "World" or "Entity" or "EntityTable" or "EntityQuery" or "EntityBatch" or "EntityWriter" && type.ContainingNamespace?.ToDisplayString() == FrameworkNamespace;
    }

    private static bool HasField(
        ITypeSymbol type,
        Func<ITypeSymbol, bool> isFound,
        int depth)
    {
        if (type is ITypeParameterSymbol || isFound(type))
        {
            return true;
        }

        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Struct } named || type.SpecialType != SpecialType.None || IsEntityType(type))
        {
            return false;
        }

        if (depth == DeepestField)
        {
            return true;
        }

        var items = ArrayFixedItems.Get(named);
        if (items != null)
        {
            return HasField(items.Type, isFound, depth + 1);
        }

        return type.GetMembers().OfType<IFieldSymbol>().Any(field => !field.IsStatic && HasField(field.Type, isFound, depth + 1));
    }
}
