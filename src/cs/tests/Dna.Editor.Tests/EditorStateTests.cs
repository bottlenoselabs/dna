// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;

namespace bottlenoselabs.Dna.Editor.Tests;

public sealed class EditorStateTests
{
    [Fact]
    public void TheEditorKeepsNothingInStaticFieldsThatASwapWouldLose()
    {
        var fields = typeof(EditorPlugin).Assembly.GetTypes()
            .Where(static x => x.Namespace == typeof(EditorPlugin).Namespace)
            .SelectMany(static x => x.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(static x => !x.IsLiteral && !x.IsInitOnly)
            .Select(static x => x.Name);

        Assert.Empty(fields);
    }
}
