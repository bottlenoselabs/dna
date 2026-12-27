// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0020;

internal sealed class EndedRefs(Dictionary<ISymbol, RefFunction> functions, PlaceFinder places)
{
    private readonly ILookup<ISymbol?, RefFunction> _callers = functions.Values
        .SelectMany(static x => x.Calls.Select(y => (Caller: x, Callee: y.TargetMethod.OriginalDefinition)))
        .Distinct()
        .ToLookup(static x => x.Callee, static x => x.Caller, SymbolEqualityComparer.Default);

    private HashSet<ISymbol>? _onlyForSystems;

    public void FollowCalls()
    {
        var pending = new Queue<RefFunction>(functions.Values);
        while (pending.Count > 0)
        {
            var function = pending.Dequeue();
            var countBefore = function.Ended.Count + function.ReadLate.Count;
            foreach (var call in function.Calls)
            {
                FollowCall(function, call);
            }

            if (function.Ended.Count + function.ReadLate.Count == countBefore)
            {
                continue;
            }

            foreach (var caller in _callers[function.Symbol])
            {
                pending.Enqueue(caller);
            }
        }
    }

    public IEnumerable<Place> GetEndedInCallee(IInvocationOperation call)
    {
        var callee = call.TargetMethod.OriginalDefinition;
        return functions.TryGetValue(callee, out var body) ? body.Ended : RefSymbols.GetEndedByMarks(callee);
    }

    public IEnumerable<HeldRef> GetHeldRefs(RefFunction function, IInvocationOperation call)
    {
        var endedPlaces = GetEnded(function, call);
        if (endedPlaces.Count == 0)
        {
            return [];
        }

        _onlyForSystems ??= FindOnlyForSystems();
        var held = GetHeldDuring(function, call, endedPlaces).Concat(GetReadInCallee(function, call));
        return _onlyForSystems.Contains(function.Symbol) ? held.Where(static x => x.Ended != Place.Entities) : held;
    }

    private static void AddUpToLimit<T>(HashSet<T> places, T added)
    {
        if (places.Count < PlaceFinder.MaximumPlaceCount)
        {
            places.Add(added);
        }
    }

    private void FollowCall(RefFunction function, IInvocationOperation call)
    {
        foreach (var ended in GetEnded(function, call).Where(static x => !x.IsMadeHere))
        {
            AddUpToLimit(function.Ended, ended);
        }

        foreach (var (held, ended, _) in GetHeldRefs(function, call))
        {
            if (RefSymbols.IsGivenByRef(held.Root) && !held.HasRootOf(ended))
            {
                AddUpToLimit(function.ReadLate, (held, ended));
            }
        }
    }

    private List<Place> GetEnded(RefFunction function, IInvocationOperation call)
    {
        return [.. GetEndedInCallee(call).SelectMany(x => places.Translate(function, call, x))];
    }

    private IEnumerable<HeldRef> GetHeldDuring(
        RefFunction function,
        IInvocationOperation call,
        List<Place> endedPlaces)
    {
        foreach (var used in function.GetUsedAfter(call).OrderBy(static x => x.Value.Syntax.SpanStart))
        {
            foreach (var held in places.GetHeld(function, used.Key, call))
            {
                foreach (var ended in endedPlaces)
                {
                    yield return new HeldRef(held, ended, used.Value);
                }
            }
        }
    }

    private IEnumerable<HeldRef> GetReadInCallee(RefFunction function, IInvocationOperation call)
    {
        if (!functions.TryGetValue(call.TargetMethod.OriginalDefinition, out var callee))
        {
            yield break;
        }

        foreach (var (heldInCallee, endedInCallee) in callee.ReadLate.ToList())
        {
            var given = PlaceFinder.GetGiven(call, heldInCallee.Root!)!;
            foreach (var held in places.Translate(function, call, heldInCallee))
            {
                foreach (var ended in places.Translate(function, call, endedInCallee))
                {
                    yield return new HeldRef(held, ended, given);
                }
            }
        }
    }

    private HashSet<ISymbol> FindOnlyForSystems()
    {
        var found = new HashSet<ISymbol>(functions.Keys.Where(CanBeOnlyForSystems), SymbolEqualityComparer.Default);
        var removedCount = found.Count;
        while (removedCount > 0)
        {
            removedCount = found.RemoveWhere(x => _callers[x].Any(y => !found.Contains(y.Symbol)));
        }

        return found;
    }

    private bool CanBeOnlyForSystems(ISymbol function)
    {
        var isHelper = !RefSymbols.IsVisible(function) && _callers[function].Any();
        return isHelper || RefSymbols.IsSystem(function.ContainingType);
    }
}
