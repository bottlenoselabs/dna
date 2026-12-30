// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Job
{
    private readonly int _slot;
    private readonly int _generation;

    internal Job(
        int slot,
        int generation)
    {
        _slot = slot;
        _generation = generation;
    }

    public bool IsDone => Jobs.IsDone(_slot, _generation);

    internal static Job Done => new(1, -1);

    internal int Slot => _slot;

    internal int Generation => _generation;

    public void Wait()
    {
        Jobs.Wait(_slot, _generation);
    }
}
