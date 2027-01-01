// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class ParallelSystemFunctions<T>
    where T : unmanaged, IParallelSystem
{
    private const int FewestRowsPerBatch = 256;
    private const int BatchesPerWorker = 4;

    public static void CreateCode(out SystemCode code)
    {
        JobTypeName<ParallelSystemBatch<T>>.Value = new StringInline(SystemDescriber<T>.Functions.GetName());
        code = new SystemCode
        {
            NameHash = SystemDescriber<T>.NameHash,
            BudgetShare = T.BudgetShare,
            ProgressesPerRun = T.ProgressesPerRun,
            Describer = SystemDescriber<T>.Functions
        };
        unsafe
        {
            code.Run = &Run;
            code.Destroy = &Destroy;
            code.AccessFunction = SystemDescriber<T>.AccessFunction;
        }
    }

    public static void Run(
        nint data,
        World world)
    {
        unsafe
        {
            ref readonly var parallel = ref *(ParallelSystemData<T>*)data;
            var rowCount = parallel.Query.Count;
            if (rowCount == 0)
            {
                return;
            }

            var batchCount = Math.Max(Jobs.WorkerThreadCount, 1) * BatchesPerWorker;
            var rowsPerBatch = Math.Max(FewestRowsPerBatch, (rowCount + batchCount - 1) / batchCount);
            var batch = new ParallelSystemBatch<T> { System = parallel.System };
            world.Schedule(batch, parallel.Query, rowsPerBatch).Wait();
        }
    }

    public static void Destroy(nint data)
    {
    }
}
