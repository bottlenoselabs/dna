// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace bottlenoselabs.Dna.Framework.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class EntityTypeGenerator : IIncrementalGenerator
{
    public const string TwoKindsId = "DnaEntities0001";
    public const string TagWithFieldsId = "DnaEntities0002";

    private const string FrameworkNamespace = "bottlenoselabs.Dna.Framework";
    private const string FrameworkPrefix = "global::" + FrameworkNamespace + ".";
    private const string Category = "bottlenoselabs.Dna.Entities";
    private const string HelpLink = "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#entity-rules";
    private const string Indent = "            ";

    private static readonly DiagnosticDescriptor TwoKinds = new(
        TwoKindsId,
        "A type used as two kinds",
        "'{0}' is used as a {1} here, but as a {2} elsewhere: a type is only one of a component, a tag, a relationship or a system",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    private static readonly DiagnosticDescriptor TagWithFields = new(
        TagWithFieldsId,
        "A tag or relationship with fields",
        "'{0}' is used as a {1}, which has no value, but it has fields: set it as a component, or take its fields away",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    private static readonly HashSet<string> FieldTypesToAdd =
    [
        "Vector2",
        "Vector3",
        "Vector4",
        "Quaternion",
        "Entity"
    ];

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var uses = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is InvocationExpressionSyntax,
            static (syntaxContext, cancellationToken) => GetUses(syntaxContext, cancellationToken))
            .SelectMany(static (found, _) => found)
            .Collect();

        context.RegisterSourceOutput(uses, static (sourceContext, found) => Emit(sourceContext, found));
    }

    internal static bool IsClosed(ITypeSymbol type)
    {
        return type switch
        {
            ITypeParameterSymbol => false,
            INamedTypeSymbol named => named.TypeArguments.All(IsClosed) && (named.ContainingType == null || IsClosed(named.ContainingType)),
            IArrayTypeSymbol array => IsClosed(array.ElementType),
            IPointerTypeSymbol pointer => IsClosed(pointer.PointedAtType),
            _ => true
        };
    }

    private static ImmutableArray<EntityTypeUse> GetUses(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (context.SemanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method
            || method.TypeArguments.Length == 0
            || method.ContainingType.ContainingNamespace.ToDisplayString() != FrameworkNamespace)
        {
            return ImmutableArray<EntityTypeUse>.Empty;
        }

        var kind = GetKind(method);
        if (kind == null)
        {
            return ImmutableArray<EntityTypeUse>.Empty;
        }

        var compilation = context.SemanticModel.Compilation;
        var uses = ImmutableArray.CreateBuilder<EntityTypeUse>();
        foreach (var typeArgument in method.TypeArguments)
        {
            if (typeArgument is not INamedTypeSymbol type
                || type.TypeKind == TypeKind.Error
                || !IsClosed(type)
                || !compilation.IsSymbolAccessibleWithin(type, compilation.Assembly))
            {
                continue;
            }

            uses.Add(new EntityTypeUse(
                type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                kind.Value,
                HasFields(type),
                GetDescribe(type, compilation),
                invocation.GetLocation()));
        }

        return uses.ToImmutable();
    }

    private static EntityTypeKind? GetKind(IMethodSymbol method)
    {
        return (method.ContainingType.Name, method.Name) switch
        {
            ("Entity", "Set" or "Get") => EntityTypeKind.Component,
            ("Entity", "Add") => method.Parameters.Length == 0 ? EntityTypeKind.Tag : EntityTypeKind.Relationship,
            ("Entity", "GetTarget") => EntityTypeKind.Relationship,
            ("Entity", "Has" or "Remove") => EntityTypeKind.None,
            ("World", "Set" or "Get" or "Has" or "Remove") => EntityTypeKind.Component,
            ("World", "AddSystem") => EntityTypeKind.System,
            ("World", "Query") => EntityTypeKind.None,
            ("EntityQuery", "With" or "Without") => EntityTypeKind.None,
            ("EntityTable", "GetSpan" or "GetSingleton") => EntityTypeKind.Component,
            ("EntityTable", "GetTargets") => EntityTypeKind.Relationship,
            _ => null
        };
    }

    private static bool HasFields(INamedTypeSymbol type)
    {
        return type.GetMembers().Any(static member => member switch
        {
            IFieldSymbol field => !field.IsStatic && !field.IsConst,
            IPropertySymbol property => !property.IsStatic && !property.IsIndexer,
            _ => false
        });
    }

    private static string GetDescribe(INamedTypeSymbol type, Compilation compilation)
    {
        var source = new StringBuilder();
        foreach (var member in type.GetMembers())
        {
            if (member.IsStatic
                || member.IsImplicitlyDeclared
                || !compilation.IsSymbolAccessibleWithin(member, compilation.Assembly))
            {
                continue;
            }

            switch (member)
            {
                case IFieldSymbol { IsConst: false } field:
                    AppendField(source, field.Name, field.Type, compilation);
                    break;
                case IPropertySymbol { IsIndexer: false, GetMethod: not null } property
                    when compilation.IsSymbolAccessibleWithin(property.GetMethod, compilation.Assembly):
                    AppendField(source, property.Name, property.Type, compilation);
                    break;
            }
        }

        return source.ToString();
    }

    private static void AppendField(
        StringBuilder source,
        string name,
        ITypeSymbol type,
        Compilation compilation)
    {
        var label = "\"" + name + "\"u8";
        var access = "value." + (SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" : string.Empty) + name;
        if (IsFormattable(type) || IsFrameworkFieldType(type))
        {
            _ = source.Append(Indent).Append("fields.Add(").Append(label).Append(", ").Append(access).Append(");\n");
            return;
        }

        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: not null } enumType
            && compilation.IsSymbolAccessibleWithin(enumType, compilation.Assembly))
        {
            AppendEnum(source, label, access, enumType);
            return;
        }

        var typeName = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat).Replace("\\", "\\\\").Replace("\"", "\\\"");
        _ = source.Append(Indent).Append("fields.AddTypeName(").Append(label).Append(", \"").Append(typeName).Append("\"u8);\n");
    }

    private static void AppendEnum(
        StringBuilder source,
        string label,
        string access,
        INamedTypeSymbol enumType)
    {
        var typeName = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var underlying = enumType.EnumUnderlyingType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var seen = new HashSet<string>();
        _ = source.Append(Indent).Append("switch (").Append(access).Append(")\n").Append(Indent).Append("{\n");
        foreach (var member in enumType.GetMembers().OfType<IFieldSymbol>())
        {
            if (!member.HasConstantValue || !seen.Add(Convert.ToString(member.ConstantValue, CultureInfo.InvariantCulture) ?? string.Empty))
            {
                continue;
            }

            var memberName = (SyntaxFacts.GetKeywordKind(member.Name) != SyntaxKind.None ? "@" : string.Empty) + member.Name;
            _ = source.Append(Indent).Append("    case ").Append(typeName).Append('.').Append(memberName).Append(":\n")
                .Append(Indent).Append("        fields.Add(").Append(label).Append(", \"").Append(member.Name).Append("\"u8);\n")
                .Append(Indent).Append("        break;\n");
        }

        _ = source.Append(Indent).Append("    default:\n")
            .Append(Indent).Append("        fields.Add(").Append(label).Append(", (").Append(underlying).Append(')').Append(access).Append(");\n")
            .Append(Indent).Append("        break;\n")
            .Append(Indent).Append("}\n");
    }

    private static bool IsFormattable(ITypeSymbol type)
    {
        return type.SpecialType switch
        {
            SpecialType.System_Boolean => true,
            SpecialType.System_Char => true,
            SpecialType.System_SByte => true,
            SpecialType.System_Byte => true,
            SpecialType.System_Int16 => true,
            SpecialType.System_UInt16 => true,
            SpecialType.System_Int32 => true,
            SpecialType.System_UInt32 => true,
            SpecialType.System_Int64 => true,
            SpecialType.System_UInt64 => true,
            SpecialType.System_Single => true,
            SpecialType.System_Double => true,
            _ => false
        };
    }

    private static bool IsFrameworkFieldType(ITypeSymbol type)
    {
        return type is INamedTypeSymbol { IsGenericType: false } named
            && FieldTypesToAdd.Contains(named.Name)
            && named.ContainingNamespace.ToDisplayString() == FrameworkNamespace;
    }

    private static void Emit(SourceProductionContext context, ImmutableArray<EntityTypeUse> uses)
    {
        if (uses.IsDefaultOrEmpty)
        {
            return;
        }

        var registrations = new StringBuilder();
        var describers = new StringBuilder();
        var count = 0;
        foreach (var group in uses.GroupBy(static use => use.Type).OrderBy(static group => group.Key, StringComparer.Ordinal))
        {
            var kind = GetKind(context, group);
            if (kind == EntityTypeKind.None)
            {
                continue;
            }

            var first = group.First();
            var describer = "EntityTypeDescriber" + count.ToString(CultureInfo.InvariantCulture);
            count++;
            _ = registrations.Append("            registry.Add").Append(kind.ToString())
                .Append('<').Append(first.Type).Append(", ").Append(describer).Append(">();\n");
            var name = first.Name.Replace("\\", "\\\\").Replace("\"", "\\\"");
            _ = describers.Append('\n')
                .Append("    file readonly struct ").Append(describer).Append(" : ").Append(FrameworkPrefix).Append("IEntityTypeDescriber<").Append(first.Type).Append(">\n")
                .Append("    {\n")
                .Append("        public global::System.ReadOnlySpan<byte> Name => \"").Append(name).Append("\"u8;\n\n")
                .Append("        public void Describe(\n")
                .Append("            in ").Append(first.Type).Append(" value,\n")
                .Append("            ").Append(FrameworkPrefix).Append("EntityFields fields)\n")
                .Append("        {\n")
                .Append(kind is EntityTypeKind.Component or EntityTypeKind.System ? first.Describe : string.Empty)
                .Append("        }\n")
                .Append("    }\n");
        }

        if (count == 0)
        {
            return;
        }

        var source = new StringBuilder();
        _ = source.Append("// <auto-generated/>\n#nullable enable\n\nnamespace ").Append(MemoryCallSiteGenerator.GeneratedNamespace).Append("\n{\n")
            .Append("    internal static class EntityTypeModule\n")
            .Append("    {\n")
            .Append("        [global::System.Runtime.CompilerServices.ModuleInitializer]\n")
            .Append("        internal static void Initialize()\n")
            .Append("        {\n")
            .Append("            ").Append(FrameworkPrefix).Append("EntityTypes.Register<EntityTypeRegistration>();\n")
            .Append("        }\n")
            .Append("    }\n\n")
            .Append("    file readonly struct EntityTypeRegistration : ").Append(FrameworkPrefix).Append("IEntityTypeRegistration\n")
            .Append("    {\n")
            .Append("        public void Register(").Append(FrameworkPrefix).Append("EntityTypeRegistry registry)\n")
            .Append("        {\n")
            .Append(registrations)
            .Append("        }\n")
            .Append("    }\n")
            .Append(describers)
            .Append("}\n");
        context.AddSource("EntityTypes.g.cs", source.ToString());
    }

    private static EntityTypeKind GetKind(SourceProductionContext context, IGrouping<string, EntityTypeUse> group)
    {
        var chosen = group.FirstOrDefault(static use => use.Kind != EntityTypeKind.None);
        if (chosen == null)
        {
            return EntityTypeKind.None;
        }

        var other = group.FirstOrDefault(use => use.Kind != EntityTypeKind.None && use.Kind != chosen.Kind);
        if (other != null)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                TwoKinds,
                other.Location,
                other.Name,
                GetKindName(other.Kind),
                GetKindName(chosen.Kind)));
            return EntityTypeKind.None;
        }

        if (chosen.Kind is EntityTypeKind.Tag or EntityTypeKind.Relationship && chosen.HasFields)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                TagWithFields,
                chosen.Location,
                chosen.Name,
                GetKindName(chosen.Kind)));
            return EntityTypeKind.None;
        }

        return chosen.Kind;
    }

    private static string GetKindName(EntityTypeKind kind)
    {
        return kind switch
        {
            EntityTypeKind.Component => "component",
            EntityTypeKind.Tag => "tag",
            EntityTypeKind.Relationship => "relationship",
            _ => "system"
        };
    }
}
