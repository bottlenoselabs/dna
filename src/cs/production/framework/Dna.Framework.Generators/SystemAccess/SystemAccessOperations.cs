// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Framework.Generators;

internal static class SystemAccessOperations
{
    private static readonly HashSet<OperationKind> KnownKinds =
    [
        OperationKind.Argument,
        OperationKind.Binary,
        OperationKind.BinaryPattern,
        OperationKind.Block,
        OperationKind.Branch,
        OperationKind.CaseClause,
        OperationKind.CompoundAssignment,
        OperationKind.Conditional,
        OperationKind.ConstantPattern,
        OperationKind.ConstructorBody,
        OperationKind.Conversion,
        OperationKind.DeclarationExpression,
        OperationKind.DeclarationPattern,
        OperationKind.DeconstructionAssignment,
        OperationKind.Decrement,
        OperationKind.DefaultValue,
        OperationKind.Discard,
        OperationKind.DiscardPattern,
        OperationKind.Empty,
        OperationKind.ExpressionStatement,
        OperationKind.FieldReference,
        OperationKind.Increment,
        OperationKind.InlineArrayAccess,
        OperationKind.InstanceReference,
        OperationKind.IsPattern,
        OperationKind.Literal,
        OperationKind.LocalFunction,
        OperationKind.LocalReference,
        OperationKind.Loop,
        OperationKind.MethodBody,
        OperationKind.NameOf,
        OperationKind.NegatedPattern,
        OperationKind.ObjectOrCollectionInitializer,
        OperationKind.ParameterReference,
        OperationKind.PropertySubpattern,
        OperationKind.Range,
        OperationKind.RecursivePattern,
        OperationKind.RelationalPattern,
        OperationKind.Return,
        OperationKind.SimpleAssignment,
        OperationKind.SizeOf,
        OperationKind.Switch,
        OperationKind.SwitchCase,
        OperationKind.SwitchExpression,
        OperationKind.SwitchExpressionArm,
        OperationKind.Tuple,
        OperationKind.Unary,
        OperationKind.Utf8String,
        OperationKind.VariableDeclaration,
        OperationKind.VariableDeclarationGroup,
        OperationKind.VariableDeclarator,
        OperationKind.VariableInitializer
    ];

    public static IEnumerable<EqualsValueClauseSyntax> GetInitializers(
        INamedTypeSymbol type,
        bool isStatic,
        CancellationToken cancellationToken)
    {
        return type.GetMembers()
            .Where(member => member.IsStatic == isStatic && member is not IFieldSymbol { IsConst: true })
            .SelectMany(GetDeclarations)
            .Select(reference => reference.GetSyntax(cancellationToken))
            .Select(static declaration => (declaration as VariableDeclaratorSyntax)?.Initializer ?? (declaration as PropertyDeclarationSyntax)?.Initializer)
            .OfType<EqualsValueClauseSyntax>();
    }

    public static bool IsOfParts(Conversion conversion, ITypeSymbol? type)
    {
        var inside = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        return inside is { IsTupleType: true } && !conversion.IsIdentity;
    }

    public static bool IsDeconstructedByCode(IOperation deconstruction, SemanticModel model)
    {
        return deconstruction.Syntax is not AssignmentExpressionSyntax syntax || HasMethod(model.GetDeconstructionInfo(syntax));
    }

    public static bool IsKnown(IOperation operation, SemanticModel model)
    {
        return operation switch
        {
            IWithOperation with => with.CloneMethod == null,
            { Kind: OperationKind.None } => operation.Syntax is StackAllocArrayCreationExpressionSyntax or ImplicitStackAllocArrayCreationExpressionSyntax || model.GetSymbolInfo(operation.Syntax).Symbol is ITypeSymbol,
            _ => KnownKinds.Contains(operation.Kind)
        };
    }

    private static IEnumerable<SyntaxReference> GetDeclarations(ISymbol member)
    {
        var declarations = member.DeclaringSyntaxReferences;
        return member.OriginalDefinition is IPropertySymbol { PartialImplementationPart: { } part } ? declarations.Concat(part.DeclaringSyntaxReferences) : declarations;
    }

    private static bool HasMethod(DeconstructionInfo deconstruction)
    {
        return deconstruction.Method != null || deconstruction.Conversion is { IsIdentity: false } || deconstruction.Nested.Any(HasMethod);
    }
}
