// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0020;

internal sealed class RefReports(
    PlaceFinder places,
    EndedRefs endedRefs,
    Action<Diagnostic> report)
{
    public void Report(RefFunction function)
    {
        foreach (var call in function.Calls)
        {
            ReportStale(function, call);
        }

        if (RefSymbols.IsVisible(function.Symbol) && function.Symbol.MethodKind == MethodKind.Ordinary)
        {
            ReportMissingMarks(function);
            ReportReadLate(function);
        }
    }

    private static string GetCode(IOperation operation)
    {
        return operation switch
        {
            { Parent: IInvocationOperation { TargetMethod.Name: "MoveNext" } } => "the foreach",
            IArgumentOperation argument => GetCode(argument.Value),
            IInstanceReferenceOperation => "this",
            _ => operation.Syntax.ToString().Split('\r', '\n')[0]
        };
    }

    private static string GetName(RefFunction function)
    {
        return function.Symbol.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
    }

    private static ISymbol GetSymbolToMark(IMethodSymbol function, Place ended)
    {
        if (ended.Root is IParameterSymbol parameter)
        {
            return parameter;
        }

        var entities = function.Parameters.FirstOrDefault(static x => RefSymbols.IsEntities(x.Type));
        return ended == Place.Entities && entities != null ? entities : function;
    }

    private static bool HasMark(IMethodSymbol function, Place ended)
    {
        var isOnFunction = ended == Place.Entities && RefSymbols.IsMarked(function);
        return isOnFunction || RefSymbols.GetEndedByMarks(function).Any(x => x.HasRootOf(ended));
    }

    private void ReportStale(RefFunction function, IInvocationOperation call)
    {
        var reported = new HashSet<string>();
        foreach (var (held, ended, use) in endedRefs.GetHeldRefs(function, call))
        {
            var code = GetCode(use);
            if (held.IsEndedBy(ended) && reported.Add(code))
            {
                var line = use.Syntax.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                report(Diagnostic.Create(
                    EndsRefAnalyzer.Stale,
                    call.Syntax.GetLocation(),
                    call.TargetMethod.Name,
                    GetEndedCode(function, call, ended),
                    code,
                    line));
            }
        }
    }

    private string GetEndedCode(
        RefFunction function,
        IInvocationOperation call,
        Place ended)
    {
        var inCallee = endedRefs.GetEndedInCallee(call).FirstOrDefault(x => places.Translate(function, call, x).Contains(ended));
        var given = inCallee.Root == null ? null : PlaceFinder.GetGiven(call, inCallee.Root);
        return given == null ? ended.ToString() : GetCode(given) + new Place(null, inCallee.Steps);
    }

    private void ReportMissingMarks(RefFunction function)
    {
        var isRunByDna = RefSymbols.IsRunByDna(function.Symbol.ContainingType);
        var reported = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var ended in function.Ended.Where(x => IsGivenOut(x) && !(isRunByDna && x == Place.Entities)))
        {
            var toMark = GetSymbolToMark(function.Symbol, ended);
            if (!HasMark(function.Symbol, ended) && reported.Add(toMark))
            {
                report(Diagnostic.Create(EndsRefAnalyzer.MissingMark, function.Symbol.Locations[0], GetName(function), ended, toMark.Name));
            }
        }
    }

    private void ReportReadLate(RefFunction function)
    {
        foreach (var (held, ended) in function.ReadLate)
        {
            var isOnlyRead = held.Root is IParameterSymbol { RefKind: RefKind.In or RefKind.RefReadOnlyParameter } or IParameterSymbol { Type.Name: "ReadOnlySpan" or "StringSpan" };
            if (ended == Place.Entities && held.IsWhole && isOnlyRead)
            {
                report(Diagnostic.Create(EndsRefAnalyzer.ReadLate, function.Symbol.Locations[0], GetName(function), held));
            }
        }
    }

    private bool IsGivenOut(Place ended)
    {
        if (ended.Root is not INamedTypeSymbol type)
        {
            return ended == Place.Entities || ended.Root is IParameterSymbol;
        }

        var given = type.GetMembers().Where(RefSymbols.IsVisible).SelectMany(x => GetGivenOut(type, x));
        return given.Any(x => x == ended || x.IsEndedBy(ended));
    }

    private ImmutableArray<Place> GetGivenOut(INamedTypeSymbol type, ISymbol member)
    {
        return member is IMethodSymbol function ? places.GetReturned(function) : [Place.OfThis(type).ToMember(member.Name)];
    }
}
