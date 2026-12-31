// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Analyzers;

internal static class GameCodeDescriptors
{
    private const string Category = "bottlenoselabs.Dna.Game";
    private const string HelpLink = "https://github.com/bottlenoselabs/dna/blob/main/docs/03-working-on-dna/03-compiler-rules.md#game-code-rules";

    public static DiagnosticDescriptor Create(
        string id,
        string title,
        string message,
        params string[] customTags)
    {
        return new DiagnosticDescriptor(id, title, message, Category, DiagnosticSeverity.Warning, isEnabledByDefault: true, helpLinkUri: HelpLink, customTags: customTags);
    }

    public static DiagnosticDescriptor CreateError(
        string id,
        string title,
        string message,
        params string[] customTags)
    {
        return new DiagnosticDescriptor(id, title, message, Category, DiagnosticSeverity.Error, isEnabledByDefault: true, helpLinkUri: HelpLink, customTags: customTags);
    }
}
