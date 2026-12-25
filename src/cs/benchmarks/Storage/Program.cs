// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Benchmarks.Storage;

var options = new MemoryOptions
{
    GeneralBudget = 2048 * MemoryOptions.Megabyte
};
var result = Memory.Initialize(options);
if (result.IsError)
{
    Log.Error("The timing couldn't start: {0}"u8, result.Error);
    return 1;
}

if (TrialPadding.Fill(args.Length) == ulong.MaxValue)
{
    Log.Info("The padding is there, so that the code lies elsewhere"u8);
}

const int caseCount = 48;
if (args.Length == 0)
{
    for (var i = 0; i < caseCount; i++)
    {
        TrialCases.Run(i);
    }
}
else
{
    var number = 0;
    foreach (var digit in args[0])
    {
        number = (number * 10) + digit - '0';
    }

    TrialCases.Run(number);
}

Memory.Shutdown();
return 0;
