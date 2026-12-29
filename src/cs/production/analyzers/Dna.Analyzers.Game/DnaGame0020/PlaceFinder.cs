// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0020;

internal sealed class PlaceFinder(Dictionary<ISymbol, RefFunction> functions)
{
    public const int MaximumPlaceCount = 64;

    private readonly Dictionary<IOperation, ImmutableArray<Place>> _places = [];

    public static IOperation? GetGiven(IOperation call, ISymbol root)
    {
        return root is INamedTypeSymbol
            ? call.ChildOperations.FirstOrDefault(static x => x is not IArgumentOperation)
            : GetArguments(call).FirstOrDefault(x => root.Equals(x.Parameter?.OriginalDefinition, SymbolEqualityComparer.Default));
    }

    public ImmutableArray<Place> Get(RefFunction function, IOperation? expression)
    {
        if (expression == null)
        {
            return [];
        }

        if (_places.TryGetValue(expression, out var known))
        {
            return known;
        }

        RuntimeHelpers.EnsureSufficientExecutionStack();
        _places[expression] = [];
        ImmutableArray<Place> places = [.. Find(function, expression).Distinct().Take(MaximumPlaceCount)];
        _places[expression] = places;
        return places;
    }

    public ImmutableArray<Place> GetHeld(
        RefFunction function,
        object variableOrOperand,
        IOperation use)
    {
        var values = variableOrOperand is IOperation operand ? [operand] : function.GetValues(variableOrOperand, use).ToList();
        return values.Count == 0
            ? [new Place(variableOrOperand as ISymbol)]
            : [.. values.Where(x => !IsCopied(function, x)).SelectMany(x => Get(function, x))];
    }

    public ImmutableArray<Place> GetReturned(IMethodSymbol function)
    {
        if (!IsRefOrCollection(function, function.ReturnType) || !functions.TryGetValue(function, out var body))
        {
            return [];
        }

        return [.. body.Returned.SelectMany(x => Get(body, x)).Where(static x => x.Root is not ILocalSymbol)];
    }

    public IEnumerable<Place> Translate(
        RefFunction caller,
        IOperation call,
        Place place)
    {
        return place.Root is INamedTypeSymbol or IParameterSymbol
            ? Get(caller, GetGiven(call, place.Root)).Select(x => x.To(place.Steps))
            : [place];
    }

    private static IEnumerable<IArgumentOperation> GetArguments(IOperation call)
    {
        return call.ChildOperations.OfType<IArgumentOperation>();
    }

    private static bool IsRef(ISymbol symbol, ITypeSymbol? type)
    {
        var isRef = symbol is IMethodSymbol { RefKind: not RefKind.None } or IPropertySymbol { RefKind: not RefKind.None } or ILocalSymbol { IsRef: true };
        return isRef || type is { IsRefLikeType: true };
    }

    private static bool IsRefOrCollection(ISymbol symbol, ITypeSymbol? type)
    {
        return IsRef(symbol, type) || RefSymbols.IsCollection(type);
    }

    private static bool IsCopied(RefFunction function, IOperation? expression)
    {
        switch (expression)
        {
            case IArgumentOperation or IFieldReferenceOperation:
                return IsCopied(function, expression.ChildOperations.FirstOrDefault());
            case IFlowCaptureReferenceOperation capture:
                return function.GetValues(capture.Id, capture).All(x => IsCopied(function, x));
            case ILocalReferenceOperation { Local.IsRef: false }:
            case IPropertyReferenceOperation { Property.RefKind: RefKind.None }:
            case IInvocationOperation { TargetMethod.RefKind: RefKind.None }:
                return expression.Type is { IsRefLikeType: false };
            default:
                return false;
        }
    }

    private static Place GetParameter(RefFunction function, IParameterSymbol parameter)
    {
        if (function.Symbol.Equals(parameter.ContainingSymbol, SymbolEqualityComparer.Default))
        {
            return new Place(parameter);
        }

        var owner = Place.OfThis(parameter.ContainingType);
        return parameter.ContainingSymbol is INamedTypeSymbol ? owner : owner.ToMember(parameter.Name);
    }

    private static IEnumerable<Place> GetFromEntities(IOperation call, ISymbol member)
    {
        if (RefSymbols.IsEntities(call.Type))
        {
            return [];
        }

        var component = (member as IMethodSymbol)?.TypeArguments.FirstOrDefault()?.Name ?? string.Empty;
        var isSingleton = member.ContainingType.Name == "World" || member.Name == "GetSingleton";
        return [(isSingleton ? Place.Singletons : Place.Entities).ToItem(component)];
    }

    private IEnumerable<Place> Find(RefFunction function, IOperation expression)
    {
        return expression switch
        {
            ILocalReferenceOperation local => GetLocal(function, local),
            IFlowCaptureReferenceOperation capture => GetVariable(function, capture.Id, capture),
            IParameterReferenceOperation parameter => [GetParameter(function, parameter.Parameter)],
            IInstanceReferenceOperation => [Place.OfThis(expression.Type)],
            IFieldReferenceOperation field => GetField(function, field),
            IInlineArrayAccessOperation item => Get(function, item.Instance).Select(static x => x.ToInlineItem()),
            IArgumentOperation { Parameter: { RefKind: RefKind.Out, Type.IsRefLikeType: true } } argument => GetGivenBack(function, argument),
            IArgumentOperation { Parameter.RefKind: RefKind.None } argument => GetOriginals(function, argument.Value),
            IArgumentOperation argument => Get(function, argument.Value),
            IConversionOperation { OperatorMethod: not null, Type.IsRefLikeType: true } conversion => GetItemsOf(function, conversion.Operand),
            IConversionOperation conversion => Get(function, conversion.Operand),
            IUtf8StringOperation => [Place.ConstantText],
            ITupleOperation tuple => tuple.Elements.SelectMany(x => Get(function, x)),
            IObjectCreationOperation { Type.IsRefLikeType: true } => GetFromArguments(function, expression),
            IImplicitIndexerReferenceOperation indexer => GetResult(function, expression, indexer.IndexerSymbol),
            IPropertyReferenceOperation property => GetResult(function, expression, property.Property),
            IInvocationOperation call => GetResult(function, expression, call.TargetMethod),
            _ => []
        };
    }

    private ImmutableArray<Place> GetVariable(
        RefFunction function,
        object variable,
        IOperation use)
    {
        ImmutableArray<Place> places = [.. function.GetValues(variable, use).SelectMany(x => Get(function, x))];
        return places.IsEmpty && variable is ISymbol symbol ? [new Place(symbol)] : places;
    }

    private ImmutableArray<Place> GetLocal(RefFunction function, ILocalReferenceOperation reference)
    {
        var local = reference.Local;
        return IsRefOrCollection(local, local.Type) ? GetVariable(function, local, reference) : [new Place(local)];
    }

    private IEnumerable<Place> GetField(RefFunction function, IFieldReferenceOperation field)
    {
        if (field.Instance == null)
        {
            return [new Place(field.Field)];
        }

        var owners = RefSymbols.IsCollection(field.Type) ? GetOriginals(function, field.Instance) : Get(function, field.Instance);
        return owners.Select(x => x.ToMember(field.Field.Name));
    }

    private IEnumerable<Place> GetOriginals(RefFunction function, IOperation copy)
    {
        foreach (var place in Get(function, copy))
        {
            if (place.Root is not ILocalSymbol local)
            {
                yield return place;
                continue;
            }

            foreach (var original in GetVariable(function, local, copy))
            {
                yield return original.To(place.Steps);
            }
        }
    }

    private IEnumerable<Place> GetResult(
        RefFunction function,
        IOperation call,
        ISymbol member)
    {
        if (!IsRefOrCollection(member, call.Type))
        {
            return [];
        }

        if (RefSymbols.IsEntities(member.ContainingType))
        {
            return GetFromEntities(call, member);
        }

        var receiver = GetGiven(call, member.ContainingType);
        var callee = (member as IMethodSymbol ?? (member as IPropertySymbol)?.GetMethod)?.OriginalDefinition;
        var returned = callee == null ? [] : GetReturned(callee);
        var isMethodOfThisProject = receiver != null && callee != null && functions.ContainsKey(callee);
        if (isMethodOfThisProject || !returned.IsEmpty)
        {
            return returned.SelectMany(x => Translate(function, call, x.IsMadeHere ? x.ToMadeBy(call) : x));
        }

        if (member is IPropertySymbol && receiver == null)
        {
            return [new Place(member)];
        }

        if (IsRef(member, call.Type))
        {
            return GetRefFromCall(function, call, member, receiver);
        }

        return member is IPropertySymbol
            ? Get(function, receiver).Select(x => x.ToMember(member.Name))
            : GetArguments(call).Where(static x => RefSymbols.IsStack(x.Value.Type)).SelectMany(x => Get(function, x)).Select(x => x.ToMadeBy(call));
    }

    private IEnumerable<Place> GetGivenBack(RefFunction function, IArgumentOperation argument)
    {
        return argument.Parent is IInvocationOperation { TargetMethod: var member } call
            ? GetRefFromCall(function, call, member, GetGiven(call, member.ContainingType))
            : [];
    }

    private IEnumerable<Place> GetRefFromCall(
        RefFunction function,
        IOperation call,
        ISymbol member,
        IOperation? receiver)
    {
        if (RefSymbols.IsCollection(receiver?.Type))
        {
            return GetItemsOf(function, receiver);
        }

        var isFromReceiver = receiver?.Type is { IsRefLikeType: true } || RefSymbols.IsUnscoped(member);
        var fromReceiver = isFromReceiver ? GetItemsOf(function, receiver) : [];
        return fromReceiver.Concat(GetFromArguments(function, call));
    }

    private IEnumerable<Place> GetFromArguments(RefFunction function, IOperation call)
    {
        return GetArguments(call).Where(static x => RefSymbols.IsGivenByRef(x.Parameter)).SelectMany(x => GetItemsOf(function, x.Value));
    }

    private IEnumerable<Place> GetItemsOf(RefFunction function, IOperation? expression)
    {
        var places = Get(function, expression);
        if (expression?.Type is { IsRefLikeType: true })
        {
            return places;
        }

        return RefSymbols.IsCollection(expression?.Type) ? places.Select(static x => x.ToItem()) : places.Select(static x => x.ToInlineItem());
    }
}
