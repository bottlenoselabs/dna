// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IJobResult<TResult>
    where TResult : unmanaged
{
    static virtual TimeSpan Budget => default;

    void Execute(
        int start,
        int end,
        out TResult result);

    void Merge(
        ref TResult result,
        in TResult batchResult);
}
