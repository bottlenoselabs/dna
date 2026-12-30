// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal struct AudioCommands
{
    public const int Capacity = 256;

    private AudioCommandItems _items;
    private uint _addedCount;
    private uint _takenCount;

    public bool TryAdd(in AudioCommand command)
    {
        if (_addedCount - Volatile.Read(ref _takenCount) == Capacity)
        {
            return false;
        }

        _items[(int)(_addedCount % Capacity)] = command;
        Volatile.Write(ref _addedCount, _addedCount + 1);
        return true;
    }

    public bool TryTake(out AudioCommand command)
    {
        if (Volatile.Read(ref _addedCount) == _takenCount)
        {
            command = default;
            return false;
        }

        command = _items[(int)(_takenCount % Capacity)];
        Volatile.Write(ref _takenCount, _takenCount + 1);
        return true;
    }
}
