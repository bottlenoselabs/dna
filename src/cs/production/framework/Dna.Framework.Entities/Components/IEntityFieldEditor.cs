// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IEntityFieldEditor
{
    static abstract bool Edit(StringSpan name, ref float value);

    static abstract bool Edit(StringSpan name, ref int value);

    static abstract bool Edit(StringSpan name, ref bool value);

    static abstract bool Edit(StringSpan name, ref Vector2 value);

    static abstract bool Edit(StringSpan name, ref Vector3 value);

    static abstract bool BeginEnum(StringSpan name, StringSpan current);

    static abstract bool EnumOption(StringSpan name, bool isCurrent);

    static abstract void EndEnum();

    static abstract void Show(StringSpan name, StringSpan value);
}
