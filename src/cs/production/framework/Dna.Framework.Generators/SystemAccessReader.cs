// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Framework.Generators;

internal sealed class SystemAccessReader
{
    private const int DeepestCall = 64;
    private const int MostVisits = 4096;

    private readonly Compilation _compilation;
    private readonly CancellationToken _cancellationToken;
    private readonly IMethodSymbol? _function;
    private readonly SortedSet<string> _reads = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _writes = new(StringComparer.Ordinal);
    private readonly HashSet<INamedTypeSymbol> _visitedStatics = new(SymbolEqualityComparer.Default);
    private readonly HashSet<INamedTypeSymbol> _visitedArguments = new(SymbolEqualityComparer.Default);
    private readonly HashSet<IMethodSymbol> _visited = new(SymbolEqualityComparer.Default);
    private SystemAccessFinding? _usesMore;
    private int _depth;
    private bool _usesMemory;
    private bool _usesStatic;
    private bool _usesEntities;
    private bool _isAlone;

    private SystemAccessReader(
        Compilation compilation,
        IMethodSymbol? function,
        CancellationToken cancellationToken)
    {
        _function = function;
        _compilation = compilation;
        _cancellationToken = cancellationToken;
    }

    public static string Read(
        INamedTypeSymbol system,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        var reader = new SystemAccessReader(compilation, function: null, cancellationToken);
        reader.VisitSystem(system);
        return reader.Write();
    }

    public static SystemAccessFinding? FindUseOfMoreThanArguments(
        IMethodSymbol function,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        var reader = new SystemAccessReader(compilation, function, cancellationToken);
        reader.Visit(function);
        reader.Find(null);
        return reader._usesMore;
    }

    public static SystemAccessFinding? FindUseOfMoreThanArguments(
        INamedTypeSymbol type,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        var reader = new SystemAccessReader(compilation, function: null, cancellationToken);
        reader.VisitStatics(type);
        return reader._usesMore;
    }

    private bool IsTooMuch => _depth == DeepestCall || _visited.Count + _visitedStatics.Count > MostVisits;

    private static IMethodSymbol? FindRun(INamedTypeSymbol system)
    {
        var runs = system.AllInterfaces
            .Where(static type => SystemAccessTypes.IsOfFramework(type, "ISystem") || SystemAccessTypes.IsOfFramework(type, "IParallelSystem"))
            .Select(type => system.FindImplementationForInterfaceMember(type.GetMembers("Run").Single()))
            .ToArray();
        return runs.Length == 1 ? runs[0] as IMethodSymbol : null;
    }

    private static bool IsChosenWhenRun(IMethodSymbol method)
    {
        return method.ContainingType.TypeKind == TypeKind.Interface
            || method.IsVirtual
            || method.IsAbstract
            || (method.IsOverride && method.ContainingType is { TypeKind: TypeKind.Class, IsSealed: false });
    }

    private static bool IsAutoAccessor(IMethodSymbol method, SyntaxNode declaration)
    {
        return method.AssociatedSymbol is IPropertySymbol && declaration is AccessorDeclarationSyntax { Body: null, ExpressionBody: null };
    }

    private static bool IsOfArrayFixed(IInvalidOperation invalid, SemanticModel model)
    {
        var array = invalid.Syntax switch
        {
            ElementAccessExpressionSyntax access => access.Expression,
            _ => null
        };
        return array != null && SystemAccessTypes.IsArrayFixed(model.GetTypeInfo(array).Type);
    }

    private bool IsOfThisProject(ISymbol symbol)
    {
        return SymbolEqualityComparer.Default.Equals(symbol.ContainingAssembly, _compilation.Assembly);
    }

    private bool IsCheckedByCaller(ITypeSymbol parameter)
    {
        var owner = parameter.ContainingSymbol;
        return SymbolEqualityComparer.Default.Equals(owner, _function) || SymbolEqualityComparer.Default.Equals(owner, _function?.ContainingType);
    }

    private void VisitSystem(INamedTypeSymbol system)
    {
        _usesMemory = SystemAccessTypes.HasMemory(system);
        var run = FindRun(system);
        if (run == null)
        {
            _isAlone = true;
            return;
        }

        Visit(run);
    }

    private void Find(SyntaxNode? place)
    {
        if (_usesMore == null && (_isAlone || _usesEntities || _usesStatic))
        {
            var what = _usesEntities ? "uses the world's entities" : _usesStatic ? "uses static state" : "has code that can't be followed";
            _usesMore = new SystemAccessFinding(place?.GetLocation(), what);
        }
    }

    private string Write()
    {
        if (_isAlone)
        {
            return "access.RunAlone();";
        }

        _reads.ExceptWith(_writes);
        var lines = _reads.Select(static type => $"access.Read<{type}>();").Concat(_writes.Select(static type => $"access.Write<{type}>();"));
        return string.Join("\n", _usesMemory ? lines.Append("access.UseMemory();") : lines);
    }

    private void Visit(IMethodSymbol method)
    {
        if (_isAlone || !_visited.Add(method))
        {
            return;
        }

        if (method is { IsImplicitlyDeclared: true, MethodKind: MethodKind.PropertyGet or MethodKind.PropertySet })
        {
            return;
        }

        var isConstructor = method.MethodKind == MethodKind.Constructor;
        var isOfStruct = method.ContainingType.TypeKind == TypeKind.Struct;
        if (method.IsImplicitlyDeclared && isConstructor && isOfStruct)
        {
            return;
        }

        if (method.IsImplicitlyDeclared || (isConstructor && !isOfStruct) || IsTooMuch)
        {
            _isAlone = true;
            return;
        }

        _depth++;
        if (isConstructor)
        {
            VisitInitializers(method, isStatic: false);
        }

        VisitCode(method);
        _depth--;
    }

    private void VisitCode(IMethodSymbol method)
    {
        var implementation = method.OriginalDefinition.PartialImplementationPart ?? method.OriginalDefinition;
        if (!IsOfThisProject(implementation) || implementation.DeclaringSyntaxReferences.Length != 1)
        {
            _isAlone = true;
            return;
        }

        VisitStaticConstructor(implementation.ContainingType);
        var declaration = implementation.DeclaringSyntaxReferences[0].GetSyntax(_cancellationToken);
        if (IsAutoAccessor(implementation, declaration))
        {
            VisitAutoProperty((IPropertySymbol)method.AssociatedSymbol!, declaration);
            return;
        }

        var model = _compilation.GetSemanticModel(declaration.SyntaxTree);
        var body = model.GetOperation(declaration, _cancellationToken);
        if (body == null)
        {
            _isAlone = true;
            return;
        }

        foreach (var operation in body.DescendantsAndSelf())
        {
            Look(operation, method, model);
            Find(operation.Syntax);
        }
    }

    private void VisitAutoProperty(IPropertySymbol property, SyntaxNode place)
    {
        if (property.IsStatic)
        {
            UseStatic(
                property.ContainingType,
                property.Type,
                canChange: property.SetMethod != null,
                place);
        }
    }

    private void UseStatic(
        ITypeSymbol? owner,
        ITypeSymbol? type,
        bool canChange,
        SyntaxNode place)
    {
        if (owner is not INamedTypeSymbol named || type == null)
        {
            _isAlone = true;
            return;
        }

        var hasMemory = SystemAccessTypes.HasMemory(type);
        _usesMemory |= hasMemory;
        _isAlone |= canChange || SystemAccessTypes.HasItemsInline(type);
        _usesStatic |= hasMemory || canChange || SystemAccessTypes.HasItemsInline(type);
        Find(place);
        VisitStatics(named);
    }

    private void VisitStaticConstructor(INamedTypeSymbol type)
    {
        var constructor = type.StaticConstructors.FirstOrDefault(static constructor => !constructor.IsImplicitlyDeclared);
        if (constructor != null)
        {
            _isAlone = true;
            _usesStatic = true;
            Find(constructor.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(_cancellationToken));
        }
    }

    private void VisitStatics(INamedTypeSymbol type)
    {
        if (_isAlone || !_visitedStatics.Add(type))
        {
            return;
        }

        if (IsTooMuch)
        {
            _isAlone = true;
            return;
        }

        if (!IsOfThisProject(type))
        {
            _isAlone |= !SystemAccessTypes.IsBelowEntities(type.ContainingAssembly) && !SystemAccessTypes.UsesOnlyArguments(type);
            return;
        }

        VisitStaticConstructor(type);
        var constructor = type.StaticConstructors.FirstOrDefault();
        if (constructor != null)
        {
            _depth++;
            VisitInitializers(constructor, isStatic: true);
            _depth--;
        }
    }

    private void VisitInitializers(IMethodSymbol constructor, bool isStatic)
    {
        var initializers = SystemAccessOperations.GetInitializers(constructor.ContainingType, isStatic, _cancellationToken);
        foreach (var initializer in initializers)
        {
            var model = _compilation.GetSemanticModel(initializer.SyntaxTree);
            var value = model.GetOperation(initializer, _cancellationToken);
            _isAlone |= value == null;
            Find(initializer);
            foreach (var operation in value?.Descendants() ?? [])
            {
                Look(operation, constructor, model);
                Find(operation.Syntax);
            }
        }
    }

    private void Look(
        IOperation operation,
        IMethodSymbol caller,
        SemanticModel model)
    {
        switch (operation)
        {
            case IInvocationOperation { TargetMethod.MethodKind: MethodKind.LocalFunction } invocation:
                _isAlone |= invocation.TargetMethod.IsGenericMethod;
                break;
            case IInvocationOperation invocation:
                Call(operation, Resolve(invocation.TargetMethod, caller));
                break;
            case IObjectCreationOperation { Constructor: { } constructor } creation:
                Call(operation, Resolve(constructor, caller));
                break;
            case IPropertyReferenceOperation reference:
                CallProperty(reference, caller);
                break;
            case IForEachLoopOperation { Syntax: CommonForEachStatementSyntax syntax } loop:
                CallIterator(
                    loop,
                    model.GetForEachStatementInfo(syntax),
                    caller,
                    model);
                break;
            case IBinaryOperation { OperatorMethod: not null, OperatorKind: BinaryOperatorKind.ConditionalAnd or BinaryOperatorKind.ConditionalOr }:
            case IBinaryOperation { Type.SpecialType: SpecialType.System_String }:
                _isAlone = true;
                break;
            case IBinaryOperation { OperatorMethod: { } method }:
                Call(operation, Resolve(method, caller));
                break;
            case IUnaryOperation { OperatorMethod: { } method }:
                Call(operation, Resolve(method, caller));
                break;
            case IConversionOperation { OperatorMethod: { } method }:
                Call(operation, Resolve(method, caller));
                break;
            case IConversionOperation conversion when SystemAccessOperations.IsOfParts(conversion.GetConversion(), conversion.Type):
            case ICompoundAssignmentOperation { Type.SpecialType: SpecialType.System_String }:
                _isAlone = true;
                break;
            case ICompoundAssignmentOperation assignment when assignment.InConversion.MethodSymbol != null || assignment.OutConversion.MethodSymbol != null:
                _isAlone = true;
                break;
            case ICompoundAssignmentOperation { OperatorMethod: { } method }:
                Call(operation, Resolve(method, caller));
                break;
            case IIncrementOrDecrementOperation { OperatorMethod: { } method }:
                Call(operation, Resolve(method, caller));
                break;
            case IImplicitIndexerReferenceOperation indexer:
                _isAlone |= !SystemAccessTypes.IsBelowEntities(indexer.IndexerSymbol.ContainingAssembly);
                break;
            case IFieldReferenceOperation { Field: { IsStatic: true, IsConst: false } field }:
                UseStatic(
                    Resolve(field.ContainingType, caller),
                    Resolve(field.Type, caller),
                    canChange: !field.IsReadOnly,
                    operation.Syntax);
                break;
            case IInvalidOperation invalid:
                CallInvalid(invalid, model);
                break;
            case IDeconstructionAssignmentOperation when SystemAccessOperations.IsDeconstructedByCode(operation, model):
            case IRecursivePatternOperation { DeconstructSymbol: not null }:
                _isAlone = true;
                break;
            default:
                _isAlone |= !SystemAccessOperations.IsKnown(operation, model);
                break;
        }

        _isAlone |= operation.Type is IPointerTypeSymbol or IFunctionPointerTypeSymbol;
    }

    private void CallInvalid(IInvalidOperation invalid, SemanticModel model)
    {
        if (IsOfArrayFixed(invalid, model))
        {
            return;
        }

        var candidates = invalid.Syntax is InvocationExpressionSyntax ? model.GetSymbolInfo(invalid.Syntax, _cancellationToken).CandidateSymbols : [];
        _isAlone |= candidates.Length == 0;
        foreach (var candidate in candidates)
        {
            _isAlone |= candidate is not IMethodSymbol { IsGenericMethod: false, ContainingType.TypeKind: not TypeKind.Interface } method || !SystemAccessTypes.IsBelowEntities(method.ContainingAssembly);
        }
    }

    private void CallProperty(IPropertyReferenceOperation reference, IMethodSymbol caller)
    {
        var property = reference.Property;
        if (property.GetMethod != null)
        {
            Call(reference, Resolve(property.GetMethod, caller));
        }

        if (property.SetMethod != null)
        {
            Call(reference, Resolve(property.SetMethod, caller));
        }
    }

    private void CallIterator(
        IForEachLoopOperation loop,
        ForEachStatementInfo info,
        IMethodSymbol caller,
        SemanticModel model)
    {
        if (loop.Syntax is not ForEachStatementSyntax
            || info.GetEnumeratorMethod == null
            || info.MoveNextMethod == null
            || info.CurrentProperty?.GetMethod == null
            || (info.DisposeMethod != null && !SystemAccessTypes.IsBelowEntities(info.MoveNextMethod.ContainingAssembly))
            || info.ElementConversion.IsUserDefined
            || SystemAccessOperations.IsOfParts(info.ElementConversion, model.GetTypeInfo(((ForEachStatementSyntax)loop.Syntax).Type).Type)
            || info.CurrentConversion.IsUserDefined)
        {
            _isAlone = true;
            return;
        }

        Call(loop, Resolve(info.GetEnumeratorMethod, caller));
        Call(loop, Resolve(info.MoveNextMethod, caller));
        Call(loop, Resolve(info.CurrentProperty.GetMethod, caller));
    }

    private void Call(IOperation operation, IMethodSymbol? method)
    {
        if (method == null || IsChosenWhenRun(method))
        {
            _isAlone = true;
            return;
        }

        if (method.ContainingAssembly?.Name == SystemAccessTypes.FrameworkAssemblyPrefix + "Entities")
        {
            CallEntities(operation, method);
            return;
        }

        if (IsOfThisProject(method))
        {
            Visit(method);
            return;
        }

        CallOtherProject(method);
    }

    private void CallOtherProject(IMethodSymbol method)
    {
        if (method is { IsImplicitlyDeclared: true, MethodKind: MethodKind.Constructor, ContainingType.TypeKind: TypeKind.Struct })
        {
            return;
        }

        foreach (var type in method.ContainingType.TypeArguments.Concat(method.TypeArguments))
        {
            VisitImplementations(type);
        }

        if (!SystemAccessTypes.IsBelowEntities(method.ContainingAssembly))
        {
            _isAlone |= !SystemAccessTypes.UsesOnlyArguments(method.ContainingType);
            _usesMemory |= SystemAccessTypes.HasMemory(method.ReturnType);
            return;
        }

        _isAlone |= method is { IsStatic: true, MethodKind: MethodKind.PropertySet }
            || SystemAccessTypes.IsUnsafe(method.ContainingType)
            || method.Parameters.Any(static parameter => parameter.Type is { IsReferenceType: true, SpecialType: not SpecialType.System_String });
    }

    private void VisitImplementations(ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol)
        {
            _isAlone |= !IsCheckedByCaller(type);
            return;
        }

        if (type is not INamedTypeSymbol named)
        {
            _isAlone = true;
            return;
        }

        if (named.TypeKind == TypeKind.Enum || !_visitedArguments.Add(named))
        {
            return;
        }

        foreach (var argument in named.TypeArguments)
        {
            VisitImplementations(argument);
        }

        if (!IsOfThisProject(named))
        {
            var isTrusted = SystemAccessTypes.IsBelowEntities(named.ContainingAssembly) || SystemAccessTypes.IsEntityType(named) || SystemAccessTypes.UsesOnlyArguments(named);
            _isAlone |= !isTrusted && (!named.AllInterfaces.IsEmpty || named.GetMembers().Any(static member => member.IsOverride));
            return;
        }

        var implementations = named.AllInterfaces
            .SelectMany(static type => type.GetMembers())
            .Select(named.FindImplementationForInterfaceMember)
            .Concat(named.GetMembers().Where(static member => member.IsOverride))
            .OfType<IMethodSymbol>();
        foreach (var implementation in implementations)
        {
            Visit(implementation);
        }
    }

    private void CallEntities(IOperation operation, IMethodSymbol method)
    {
        switch (method.ContainingType.Name, method.Name)
        {
            case ("EntityBatch", "Read"):
            case ("EntityBatch" or "EntityTable", "GetSingleton"):
            case ("World", "Has"):
                Add(method, _reads);
                break;
            case ("EntityBatch", "Write"):
                Add(method, _writes);
                break;
            case ("World" or "Entity", "Get"):
            case ("EntityTable", "GetSpan"):
                Add(method, SystemAccessUse.IsRead(operation) ? _reads : _writes);
                break;
            case ("World", "get_IsAlive" or "get_Name" or "get_Count"):
            case ("Entity", "Has" or "GetTarget" or "Equals" or "GetHashCode" or "op_Equality" or "op_Inequality" or "get_IsNone" or "get_IsAlive" or "get_Slot" or ".ctor"):
            case ("EntityTable", "Has" or "GetEntities" or "GetTargets" or "get_Count" or "get_AllRows"):
            case ("EntityQuery", "GetEnumerator" or "get_Count" or "get_IsNone"):
            case ("EntityBatch", "GetEntities" or "GetTargets" or "GetEnumerator" or "get_Count"):
            case ("EntityQueryIterator" or "EntityRowIterator" or "EntityRow" or "EntityWriter", _):
                break;
            default:
                _isAlone = true;
                _usesEntities = true;
                break;
        }
    }

    private void Add(IMethodSymbol method, SortedSet<string> types)
    {
        _usesEntities = true;
        var type = method.TypeArguments.Length == 1 ? method.TypeArguments[0] : null;
        if (type is not INamedTypeSymbol named || !EntityTypeGenerator.IsClosed(named) || !_compilation.IsSymbolAccessibleWithin(named, _compilation.Assembly))
        {
            _isAlone = true;
            return;
        }

        types = SystemAccessTypes.HasItemsInline(type) ? _writes : types;
        _ = types.Add(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
        _usesMemory |= SystemAccessTypes.HasMemory(type);
    }

    private IMethodSymbol? Resolve(IMethodSymbol method, IMethodSymbol caller)
    {
        var type = Resolve(method.ContainingType, caller);
        if (type is not INamedTypeSymbol owner)
        {
            return method.ContainingType == null ? method : null;
        }

        var found = owner.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(member => SymbolEqualityComparer.Default.Equals(member.OriginalDefinition, method.OriginalDefinition));
        if (found == null || found.TypeArguments.Length == 0)
        {
            return found;
        }

        var arguments = method.TypeArguments.Select(argument => Resolve(argument, caller)).ToArray();
        return arguments.Any(static argument => argument is null) ? null : found.ConstructedFrom.Construct(arguments!);
    }

    private ITypeSymbol? Resolve(ITypeSymbol? type, IMethodSymbol caller)
    {
        switch (type)
        {
            case ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Method } parameter:
                return parameter.Ordinal < caller.TypeArguments.Length ? caller.TypeArguments[parameter.Ordinal] : null;
            case ITypeParameterSymbol parameter:
                return FindTypeArgument(parameter, caller.ContainingType);
            case INamedTypeSymbol { IsGenericType: true, IsTupleType: false } named:
                return ResolveGeneric(named, caller);
            case INamedTypeSymbol named:
                return EntityTypeGenerator.IsClosed(named) ? named : null;
            default:
                return type;
        }
    }

    private INamedTypeSymbol? ResolveGeneric(INamedTypeSymbol type, IMethodSymbol caller)
    {
        var definition = type.ConstructedFrom;
        if (type.ContainingType is { IsGenericType: true })
        {
            var outer = Resolve(type.ContainingType, caller) as INamedTypeSymbol;
            definition = outer?.GetTypeMembers(type.Name, type.Arity).Single();
        }

        var arguments = type.TypeArguments.Select(argument => Resolve(argument, caller)).ToArray();
        if (definition == null || arguments.Any(static argument => argument is null))
        {
            return null;
        }

        return arguments.Length == 0 ? definition : definition.Construct(arguments!);
    }

    private static ITypeSymbol? FindTypeArgument(ITypeParameterSymbol parameter, INamedTypeSymbol? type)
    {
        while (type != null)
        {
            if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, parameter.ContainingSymbol))
            {
                return type.TypeArguments[parameter.Ordinal];
            }

            type = type.ContainingType;
        }

        return null;
    }
}
