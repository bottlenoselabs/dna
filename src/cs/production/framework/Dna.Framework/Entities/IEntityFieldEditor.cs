// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IEntityFieldEditor
{
    static abstract bool Edit(ReadOnlySpan<byte> name, ref float value);

    static abstract bool Edit(ReadOnlySpan<byte> name, ref int value);

    static abstract bool Edit(ReadOnlySpan<byte> name, ref bool value);

    static abstract bool Edit(ReadOnlySpan<byte> name, ref Vector2 value);

    static abstract bool Edit(ReadOnlySpan<byte> name, ref Vector3 value);

    static abstract bool BeginEnum(ReadOnlySpan<byte> name, ReadOnlySpan<byte> current);

    static abstract bool EnumOption(ReadOnlySpan<byte> name, bool isCurrent);

    static abstract void EndEnum();

    static abstract void Show(ReadOnlySpan<byte> name, ReadOnlySpan<byte> value);
}
