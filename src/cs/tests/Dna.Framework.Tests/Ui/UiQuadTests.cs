// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class UiQuadTests
{
    [Fact]
    public void WhenAQuadIsLaidOut_ThenItHasNoPadding()
    {
        var fieldBytes = typeof(UiQuad).GetFields().Sum(static field => GetSize(field.FieldType));

        Assert.Equal(fieldBytes, Unsafe.SizeOf<UiQuad>());
    }

    private static int GetSize(Type type)
    {
        return Marshal.SizeOf(type.IsEnum ? Enum.GetUnderlyingType(type) : type);
    }
}
