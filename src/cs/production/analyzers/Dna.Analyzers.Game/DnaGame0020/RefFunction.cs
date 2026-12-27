// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0020;

internal sealed class RefFunction
{
    private readonly Dictionary<BasicBlock, ImmutableArray<IOperation>> _operations = [];
    private readonly Dictionary<IOperation, (BasicBlock Block, int Index)> _positions = [];
    private readonly ILookup<object, IOperation> _assignments;
    private Dictionary<IOperation, ImmutableDictionary<object, IOperation>>? _usedAfter;

    public RefFunction(IMethodSymbol symbol, ControlFlowGraph graph)
    {
        foreach (var block in graph.Blocks)
        {
            _operations[block] = GetInOrderOfEvaluation(block);
            foreach (var operation in _operations[block])
            {
                _positions[operation] = (block, _positions.Count);
            }
        }

        var operations = graph.Blocks.SelectMany(x => _operations[x]).ToList();
        var returning = graph.Blocks.Where(static x => x.FallThroughSuccessor?.Semantics == ControlFlowBranchSemantics.Return);
        Symbol = symbol;
        Calls = [.. operations.OfType<IInvocationOperation>()];
        Returned = [.. returning.Select(static x => x.BranchValue).OfType<IOperation>()];
        Ended = [.. RefSymbols.GetEndedByMarks(symbol)];
        _assignments = operations.Where(static x => GetChanged(x) != null).ToLookup(static x => GetChanged(x)!);
    }

    public IMethodSymbol Symbol { get; }

    public ImmutableArray<IInvocationOperation> Calls { get; }

    public ImmutableArray<IOperation> Returned { get; }

    public HashSet<Place> Ended { get; }

    public HashSet<(Place Held, Place Ended)> ReadLate { get; } = [];

    public IEnumerable<IOperation> GetValues(object variable, IOperation use)
    {
        var (block, index) = _positions[use];
        var assignments = _assignments[variable];
        var earlierInBlock = assignments.Where(x => _positions[x].Block == block && _positions[x].Index < index).ToList();
        var last = earlierInBlock.FindLastIndex(static x => RefVariables.GetAssigned(x) != null);
        var reaching = last < 0 ? assignments : earlierInBlock.Skip(last);
        return reaching.Select(static x => x is IArgumentOperation ? x : x.ChildOperations.Last());
    }

    public ImmutableDictionary<object, IOperation> GetUsedAfter(IOperation call)
    {
        _usedAfter ??= FindUsedAfter();
        return _usedAfter[call];
    }

    private static object? GetChanged(IOperation operation)
    {
        return RefVariables.GetAssigned(operation) ?? RefVariables.GetFilled(operation);
    }

    private static ImmutableArray<IOperation> GetInOrderOfEvaluation(BasicBlock block)
    {
        var operations = new List<IOperation>();
        var pending = new Stack<IOperation>(block.BranchValue == null ? block.Operations : block.Operations.Add(block.BranchValue));
        while (pending.Count > 0)
        {
            var operation = pending.Pop();
            operations.Add(operation);
            foreach (var child in operation.ChildOperations)
            {
                pending.Push(child);
            }
        }

        operations.Reverse();
        return [.. operations];
    }

    private Dictionary<IOperation, ImmutableDictionary<object, IOperation>> FindUsedAfter()
    {
        var usedAfter = new Dictionary<IOperation, ImmutableDictionary<object, IOperation>>();
        var usedAtEnd = _operations.Keys.ToDictionary(static x => x, static _ => ImmutableDictionary<object, IOperation>.Empty);
        var pending = new Stack<BasicBlock>(_operations.Keys);
        while (pending.Count > 0)
        {
            var block = pending.Pop();
            var used = usedAtEnd[block];
            foreach (var operation in _operations[block].Reverse())
            {
                if (RefVariables.GetAssigned(operation) is { } assigned)
                {
                    used = used.Remove(assigned);
                }

                used = used.Remove(operation);
                usedAfter[operation] = used;
                if (RefVariables.GetUsed(operation) is { } variable)
                {
                    used = used.SetItem(variable, operation);
                }

                foreach (var operand in operation.ChildOperations.Where(RefVariables.IsWaitingOperand))
                {
                    used = used.SetItem(operand, operand);
                }
            }

            foreach (var earlier in block.Predecessors.Select(static x => x.Source))
            {
                var countBefore = usedAtEnd[earlier].Count;
                usedAtEnd[earlier] = usedAtEnd[earlier].SetItems(used);
                if (usedAtEnd[earlier].Count > countBefore)
                {
                    pending.Push(earlier);
                }
            }
        }

        return usedAfter;
    }
}
