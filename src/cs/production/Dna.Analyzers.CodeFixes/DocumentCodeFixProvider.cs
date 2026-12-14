// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace bottlenoselabs.Dna.Analyzers;

public abstract class DocumentCodeFixProvider : CodeFixProvider
{
    protected abstract string Title { get; }

    public override FixAllProvider GetFixAllProvider()
    {
        return FixAllProvider.Create(async (context, document, diagnostics) =>
        {
            return await FixAsync(document, diagnostics, context.CancellationToken).ConfigureAwait(false);
        });
    }

    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var action = CodeAction.Create(Title, cancellationToken => FixAsync(context.Document, context.Diagnostics, cancellationToken), Title);
        context.RegisterCodeFix(action, context.Diagnostics);
        return Task.CompletedTask;
    }

    protected abstract Task<Document> FixAsync(
        Document document,
        ImmutableArray<Diagnostic> diagnostics,
        CancellationToken cancellationToken);
}
