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
    public const string NotComparableId = "DnaEntities0003";

    private const string FrameworkNamespace = "bottlenoselabs.Dna.Framework";
    private const string FrameworkPrefix = "global::" + FrameworkNamespace + ".";
    private const string StringSpanName = FrameworkPrefix + "StringSpan";
    private const string Category = "bottlenoselabs.Dna.Entities";
    private const string HelpLink = "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#entity-rules";
    private const string Indent = "            ";
    private const string PluginInterfaceName = FrameworkNamespace + ".IPlugin";
    private const string GameLibraryInterfaceName = FrameworkNamespace + ".IGameLibrary";
    private const string ModulePrefix = "EntityTypeModule_";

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

    private static readonly DiagnosticDescriptor NotComparable = new(
        NotComparableId,
        "State that can't be compared",
        "'{0}' counts as the game's state, but its field '{1}' has a pointer, a pool's handle or a layout that isn't known, which can't be compared with a recording's: mark '{0}' with [NotState], or only the field or its type if it's a pointer or a handle",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    private static readonly HashSet<string> FieldTypesToAdd =
    [
        FrameworkNamespace + ".Vector2",
        FrameworkNamespace + ".Vector3",
        FrameworkNamespace + ".Vector4",
        FrameworkNamespace + ".Quaternion",
        FrameworkNamespace + ".Matrix3x2",
        FrameworkNamespace + ".Entity"
    ];

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var uses = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is InvocationExpressionSyntax,
            static (syntaxContext, cancellationToken) => GetUses(syntaxContext, cancellationToken))
            .SelectMany(static (found, _) => found)
            .Collect();
        var plugins = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is StructDeclarationSyntax { BaseList: not null },
            static (syntaxContext, cancellationToken) => GetPlugin(syntaxContext, cancellationToken))
            .Where(static plugin => plugin != null)
            .Collect();
        var modules = context.CompilationProvider.Select(static (compilation, _) => GetModules(compilation));

        context.RegisterSourceOutput(
            uses.Combine(plugins).Combine(modules),
            static (sourceContext, found) => Emit(
                sourceContext,
                found.Left.Left,
                found.Left.Right,
                found.Right));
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

    private static EntityPlugin? GetPlugin(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var declaration = (StructDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) is not INamedTypeSymbol { IsGenericType: false } type
            || !type.Interfaces.Any(static x => x.ToDisplayString() is PluginInterfaceName or GameLibraryInterfaceName))
        {
            return null;
        }

        return new EntityPlugin(type.ContainingNamespace.ToDisplayString(), type.Name);
    }

    private static EntityTypeModules GetModules(Compilation compilation)
    {
        var referenced = compilation.SourceModule.ReferencedAssemblySymbols
            .Select(static assembly => (Assembly: assembly, Name: GetModuleName(assembly.Name)))
            .Where(static x => x.Assembly.GetTypeByMetadataName(CallSiteGenerator.GeneratedNamespace + "." + x.Name) != null)
            .Select(static x => x.Name)
            .OrderBy(static name => name, StringComparer.Ordinal);
        return new EntityTypeModules(GetModuleName(compilation.AssemblyName ?? string.Empty), string.Join(";", referenced));
    }

    private static string GetModuleName(string assemblyName)
    {
        return ModulePrefix + string.Concat(assemblyName.Select(static character => char.IsLetterOrDigit(character) ? character : '_'));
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
                GetInspect(type, compilation),
                TypeLayout.Write(type, compilation, hasConstants: false),
                StateLayoutBuilder.Create(type),
                kind is EntityTypeKind.System or EntityTypeKind.ParallelSystem ? SystemAccessReader.Read(type, compilation, cancellationToken) : string.Empty,
                SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly),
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
            ("World", "AddSystem") => method.Parameters.Any(static x => x.Type.Name == "EntityQuery") ? EntityTypeKind.ParallelSystem : EntityTypeKind.System,
            ("World", "Query") => EntityTypeKind.None,
            ("EntityQuery", "With" or "Without") => EntityTypeKind.None,
            ("EntityComponents", "GetIndex") => EntityTypeKind.None,
            ("EntityTable", "GetSpan" or "GetSingleton") => EntityTypeKind.Component,
            ("EntityBatch", "Read" or "Write" or "GetSingleton") => EntityTypeKind.Component,
            ("EntityTable" or "EntityBatch", "GetTargets") => EntityTypeKind.Relationship,
            _ => null
        };
    }

    private static bool HasFields(INamedTypeSymbol type)
    {
        return ArrayFixedItems.Get(type) != null || type.GetMembers().Any(static member => member switch
        {
            IFieldSymbol field => !field.IsStatic && !field.IsConst,
            IPropertySymbol property => !property.IsStatic && !property.IsIndexer,
            _ => false
        });
    }

    private static string GetInspect(INamedTypeSymbol type, Compilation compilation)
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

            var isState = IsState(member);
            if (!isState)
            {
                _ = source.Append(Indent).Append("if (!fields.IsStateOnly)\n").Append(Indent).Append("{\n");
            }

            switch (member)
            {
                case IFieldSymbol { IsConst: false } field:
                    AppendField(
                        source,
                        field.Name,
                        field.Type,
                        compilation,
                        field.IsReadOnly ? FieldAccess.Read : FieldAccess.Field);
                    break;
                case IPropertySymbol { IsIndexer: false, GetMethod: not null } property
                    when compilation.IsSymbolAccessibleWithin(property.GetMethod, compilation.Assembly):
                    AppendField(
                        source,
                        property.Name,
                        property.Type,
                        compilation,
                        GetPropertyAccess(property, compilation));
                    break;
            }

            if (!isState)
            {
                _ = source.Append(Indent).Append("}\n");
            }
        }

        return source.ToString();
    }

    private static bool IsState(ISymbol member)
    {
        var field = member as IFieldSymbol
            ?? member.ContainingType.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(x => SymbolEqualityComparer.Default.Equals(x.AssociatedSymbol, member));
        return field != null && !StateLayoutBuilder.IsMarked(field);
    }

    private static FieldAccess GetPropertyAccess(IPropertySymbol property, Compilation compilation)
    {
        var isWritable = property.SetMethod is { IsInitOnly: false } setter
            && compilation.IsSymbolAccessibleWithin(setter, compilation.Assembly);
        return isWritable ? FieldAccess.Property : FieldAccess.Read;
    }

    private static void AppendField(
        StringBuilder source,
        string name,
        ITypeSymbol type,
        Compilation compilation,
        FieldAccess fieldAccess)
    {
        var label = "\"" + name + "\"u8";
        var access = "value." + (SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" : string.Empty) + name;
        if (fieldAccess == FieldAccess.Field && IsEditable(type))
        {
            _ = source.Append(Indent).Append("_ = fields.Edit(").Append(label).Append(", ref ").Append(access).Append(");\n");
            return;
        }

        if (fieldAccess == FieldAccess.Property && IsEditable(type))
        {
            _ = source.Append(Indent).Append("{\n")
                .Append(Indent).Append("    var edited = ").Append(access).Append(";\n")
                .Append(Indent).Append("    if (fields.Edit(").Append(label).Append(", ref edited))\n")
                .Append(Indent).Append("    {\n")
                .Append(Indent).Append("        ").Append(access).Append(" = edited;\n")
                .Append(Indent).Append("    }\n")
                .Append(Indent).Append("}\n");
            return;
        }

        if (IsFormattable(type) || IsDnaFieldType(type))
        {
            _ = source.Append(Indent).Append("fields.Show(").Append(label).Append(", ").Append(access).Append(");\n");
            return;
        }

        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: not null } enumType
            && compilation.IsSymbolAccessibleWithin(enumType, compilation.Assembly))
        {
            if (fieldAccess == FieldAccess.Read)
            {
                AppendEnum(source, label, access, enumType);
            }
            else
            {
                AppendEditableEnum(source, label, access, enumType);
            }

            return;
        }

        var typeName = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat).Replace("\\", "\\\\").Replace("\"", "\\\"");
        _ = source.Append(Indent).Append("fields.ShowTypeName(").Append(label).Append(", \"").Append(typeName).Append("\"u8);\n");
    }

    private static bool IsEditable(ITypeSymbol type)
    {
        if (type.SpecialType is SpecialType.System_Single or SpecialType.System_Int32 or SpecialType.System_Boolean)
        {
            return true;
        }

        return type is INamedTypeSymbol { IsGenericType: false, Name: "Vector2" or "Vector3" } named
            && named.ContainingNamespace.ToDisplayString() == FrameworkNamespace;
    }

    private static void AppendEnum(
        StringBuilder source,
        string label,
        string access,
        INamedTypeSymbol enumType)
    {
        var typeName = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var underlying = enumType.EnumUnderlyingType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        _ = source.Append(Indent).Append("switch (").Append(access).Append(")\n").Append(Indent).Append("{\n");
        foreach (var memberName in GetEnumMemberNames(enumType))
        {
            _ = source.Append(Indent).Append("    case ").Append(typeName).Append('.').Append(GetIdentifier(memberName)).Append(":\n")
                .Append(Indent).Append("        fields.Show(").Append(label).Append(", \"").Append(memberName).Append("\"u8);\n")
                .Append(Indent).Append("        break;\n");
        }

        _ = source.Append(Indent).Append("    default:\n")
            .Append(Indent).Append("        fields.Show(").Append(label).Append(", (").Append(underlying).Append(')').Append(access).Append(");\n")
            .Append(Indent).Append("        break;\n")
            .Append(Indent).Append("}\n");
    }

    private static void AppendEditableEnum(
        StringBuilder source,
        string label,
        string access,
        INamedTypeSymbol enumType)
    {
        var typeName = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var names = GetEnumMemberNames(enumType);
        _ = source.Append(Indent).Append("{\n")
            .Append(Indent).Append("    ").Append(StringSpanName).Append(" current = ").Append(access).Append(" switch\n")
            .Append(Indent).Append("    {\n");
        foreach (var memberName in names)
        {
            _ = source.Append(Indent).Append("        ").Append(typeName).Append('.').Append(GetIdentifier(memberName)).Append(" => \"").Append(memberName).Append("\"u8,\n");
        }

        _ = source.Append(Indent).Append("        _ => default\n")
            .Append(Indent).Append("    };\n")
            .Append(Indent).Append("    if (fields.BeginEnum(").Append(label).Append(", current))\n")
            .Append(Indent).Append("    {\n");
        foreach (var memberName in names)
        {
            var member = typeName + "." + GetIdentifier(memberName);
            _ = source.Append(Indent).Append("        if (fields.EnumOption(\"").Append(memberName).Append("\"u8, ").Append(access).Append(" == ").Append(member).Append("))\n")
                .Append(Indent).Append("        {\n")
                .Append(Indent).Append("            ").Append(access).Append(" = ").Append(member).Append(";\n")
                .Append(Indent).Append("        }\n\n");
        }

        _ = source.Append(Indent).Append("        fields.EndEnum();\n")
            .Append(Indent).Append("    }\n")
            .Append(Indent).Append("}\n");
    }

    private static List<string> GetEnumMemberNames(INamedTypeSymbol enumType)
    {
        var names = new List<string>();
        var seen = new HashSet<string>();
        var members = enumType.GetMembers().OfType<IFieldSymbol>();
        foreach (var member in members)
        {
            if (member.HasConstantValue && seen.Add(Convert.ToString(member.ConstantValue, CultureInfo.InvariantCulture) ?? string.Empty))
            {
                names.Add(member.Name);
            }
        }

        return names;
    }

    private static string GetIdentifier(string name)
    {
        return (SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" : string.Empty) + name;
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

    private static bool IsDnaFieldType(ITypeSymbol type)
    {
        return FieldTypesToAdd.Contains(type.ToDisplayString());
    }

    private static void Emit(
        SourceProductionContext context,
        ImmutableArray<EntityTypeUse> uses,
        ImmutableArray<EntityPlugin?> plugins,
        EntityTypeModules modules)
    {
        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\n");
        var headerLength = source.Length;
        var hasTypes = AppendTypes(
            context,
            source,
            uses,
            modules.Name);
        AppendPlugins(
            source,
            plugins,
            modules,
            hasTypes);
        if (source.Length > headerLength)
        {
            context.AddSource("EntityTypes.g.cs", source.ToString());
        }
    }

    private static void AppendPlugins(
        StringBuilder source,
        ImmutableArray<EntityPlugin?> plugins,
        EntityTypeModules modules,
        bool hasTypes)
    {
        var names = modules.Referenced.Split([';'], StringSplitOptions.RemoveEmptyEntries).ToList();
        if (hasTypes)
        {
            names.Add(modules.Name);
        }

        foreach (var plugin in plugins.Distinct())
        {
            _ = source.Append("\nnamespace ").Append(plugin!.Namespace).Append("\n{\n")
                .Append("    partial struct ").Append(plugin.Name).Append("\n    {\n")
                .Append("        public static void RegisterEntityTypes(").Append(FrameworkPrefix).Append("EntityRegistry registry)\n        {\n");
            foreach (var name in names)
            {
                _ = source.Append(Indent).Append("global::").Append(CallSiteGenerator.GeneratedNamespace).Append('.').Append(name).Append(".Register(registry);\n");
            }

            _ = source.Append("        }\n    }\n}\n");
        }
    }

    private static bool AppendTypes(
        SourceProductionContext context,
        StringBuilder source,
        ImmutableArray<EntityTypeUse> uses,
        string moduleName)
    {
        var registrations = new StringBuilder();
        var describers = new StringBuilder();
        var count = 0;
        var hasTypes = false;
        var groups = uses.GroupBy(static use => use.Type).OrderBy(static group => group.Key, StringComparer.Ordinal);
        foreach (var group in groups)
        {
            var kind = GetKind(context, group);
            if (kind == null)
            {
                continue;
            }

            var first = group.First();
            var nameHash = GetHashLiteral(first.Type);
            if (kind == EntityTypeKind.None)
            {
                hasTypes = true;
                _ = registrations.Append("            registry.AddName<").Append(first.Type).Append(">(").Append(nameHash).Append(");\n");
                continue;
            }

            if (first.State.Problem != null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NotComparable,
                    first.Location,
                    first.Name,
                    first.State.Problem));
            }

            var describer = "EntityTypeDescriber" + count.ToString(CultureInfo.InvariantCulture);
            count++;
            hasTypes = true;
            _ = registrations.Append("            registry.Add").Append(kind.ToString())
                .Append('<').Append(first.Type).Append(", ").Append(describer).Append(">();\n");
            var isSystem = kind is EntityTypeKind.System or EntityTypeKind.ParallelSystem;
            var name = first.Name.Replace("\\", "\\\\").Replace("\"", "\\\"");
            _ = describers.Append('\n')
                .Append("    file readonly struct ").Append(describer).Append(" : ").Append(FrameworkPrefix).Append(isSystem ? "ISystemDescriber<" : "IEntityTypeDescriber<").Append(first.Type).Append(">\n")
                .Append("    {\n")
                .Append("        public ").Append(StringSpanName).Append(" Name => \"").Append(name).Append("\"u8;\n\n")
                .Append("        public ulong NameHash => ").Append(nameHash).Append(";\n\n")
                .Append("        public bool IsOwn => ").Append(first.IsOwn ? "true" : "false").Append(";\n\n")
                .Append("        public ulong LayoutHash => ").Append(GetHashLiteral(kind + ";" + first.Layout)).Append(";\n\n")
                .Append("        public bool IsState => ").Append(first.State.IsState ? "true" : "false").Append(";\n\n")
                .Append("        public int StateSizeBytes => ").Append(first.State.SizeBytes).Append(";\n\n")
                .Append("        public global::System.ReadOnlySpan<int> StateRanges => ").Append(first.State.Ranges).Append(";\n\n")
                .Append("        public global::System.ReadOnlySpan<int> EntityOffsets => ").Append(first.State.EntityOffsets).Append(";\n\n")
                .Append("        public ulong StateLayoutHash => ").Append(GetHashLiteral(first.State.Fields)).Append(";\n\n")
                .Append("        public void Inspect(\n")
                .Append("            ref ").Append(first.Type).Append(" value,\n")
                .Append("            ").Append(FrameworkPrefix).Append("EntityFields fields)\n")
                .Append("        {\n")
                .Append(kind == EntityTypeKind.Component || isSystem ? first.Inspect : string.Empty)
                .Append("        }\n")
                .Append(isSystem ? GetAccessFunction(group.First(use => use.Kind == kind).Access) : string.Empty)
                .Append("    }\n");
        }

        if (!hasTypes)
        {
            return false;
        }

        _ = source.Append("\nnamespace ").Append(CallSiteGenerator.GeneratedNamespace).Append("\n{\n")
            .Append("    public static class ").Append(moduleName).Append('\n')
            .Append("    {\n")
            .Append("        [global::System.Runtime.CompilerServices.ModuleInitializer]\n")
            .Append("        public static void Initialize()\n")
            .Append("        {\n")
            .Append("            ").Append(FrameworkPrefix).Append("EntityRegistry.Register<EntityTypeRegistration>();\n")
            .Append("        }\n\n")
            .Append("        public static void Register(").Append(FrameworkPrefix).Append("EntityRegistry registry)\n")
            .Append("        {\n")
            .Append("            default(EntityTypeRegistration).Register(registry);\n")
            .Append("        }\n")
            .Append("    }\n\n")
            .Append("    file readonly struct EntityTypeRegistration : ").Append(FrameworkPrefix).Append("IEntityTypeRegistration\n")
            .Append("    {\n")
            .Append("        public void Register(").Append(FrameworkPrefix).Append("EntityRegistry registry)\n")
            .Append("        {\n")
            .Append(registrations)
            .Append("        }\n")
            .Append("    }\n")
            .Append(describers)
            .Append("}\n");
        return true;
    }

    private static string GetAccessFunction(string access)
    {
        var lines = access.Length == 0 ? string.Empty : Indent + access.Replace("\n", "\n" + Indent) + "\n";
        return "\n        public void AddAccess(ref " + FrameworkPrefix + "SystemAccess access)\n        {\n" + lines + "        }\n";
    }

    private static string GetHashLiteral(string text)
    {
        return "0x" + TextHash.Get(text).ToString("x16", CultureInfo.InvariantCulture);
    }

    private static EntityTypeKind? GetKind(SourceProductionContext context, IGrouping<string, EntityTypeUse> group)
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
            return null;
        }

        if (chosen.Kind is EntityTypeKind.Tag or EntityTypeKind.Relationship && chosen.HasFields)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                TagWithFields,
                chosen.Location,
                chosen.Name,
                GetKindName(chosen.Kind)));
            return null;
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
            EntityTypeKind.ParallelSystem => "parallel system",
            _ => "system"
        };
    }
}
