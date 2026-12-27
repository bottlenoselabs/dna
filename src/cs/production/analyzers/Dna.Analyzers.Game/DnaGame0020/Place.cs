// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Analyzers.DnaGame0020;

internal readonly record struct Place(ISymbol? Root, string Steps = "")
{
    private const char MemberStep = '.';
    private const char ItemStep = '[';
    private const char InlineItemStep = '{';
    private const char CallStep = '|';

    public static Place Entities { get; } = new(null, "entities");

    public static Place Singletons { get; } = new(null, "world");

    public static Place ConstantText { get; } = new(null, "text");

    public bool IsWhole => Steps.Length == 0;

    public bool IsMadeHere => Root is ILocalSymbol or IParameterSymbol { RefKind: RefKind.Out } || Steps.Contains(CallStep);

    public static Place OfThis(ITypeSymbol? type)
    {
        return new Place(type?.OriginalDefinition);
    }

    public Place ToMember(string name)
    {
        return To(MemberStep + name);
    }

    public Place ToItem(string component = "")
    {
        return To($"{ItemStep}{component}]");
    }

    public Place ToInlineItem()
    {
        return To($"{InlineItemStep}}}");
    }

    public Place ToMadeBy(IOperation call)
    {
        return To($"{CallStep}{call.Syntax.SpanStart}");
    }

    public Place To(string steps)
    {
        return this with { Steps = Steps + steps };
    }

    public bool HasRootOf(Place other)
    {
        return SymbolEqualityComparer.Default.Equals(Root, other.Root);
    }

    public bool IsEndedBy(Place ended)
    {
        if (!HasRootOf(ended) || !Steps.StartsWith(ended.Steps, StringComparison.Ordinal))
        {
            return false;
        }

        var steps = Steps.Substring(ended.Steps.Length);
        var isPart = steps.IndexOfAny([MemberStep, ItemStep, InlineItemStep, CallStep]) == 0;
        var item = steps.IndexOfAny([ItemStep, InlineItemStep]);
        var isInItemsOwnArray = steps.LastIndexOf(ItemStep) > item;
        return isPart && item >= 0 && !isInItemsOwnArray;
    }

    public override string ToString()
    {
        var root = Root is INamedTypeSymbol ? "this" : Root?.Name;
        return this == Entities ? "all entities" : root + Steps.Replace(InlineItemStep, ItemStep).Replace('}', ']');
    }
}
