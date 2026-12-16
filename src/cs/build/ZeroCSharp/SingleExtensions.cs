// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace System;

internal static class SingleExtensions
{
    extension(float)
    {
        public static float Lerp(
            float value1,
            float value2,
            float amount)
        {
            double product = value1 * (double)(1.0f - amount);
            double addend = value2 * amount;
            var sum = product + addend;
            var addendInSum = sum - product;
            var error = (product - (sum - addendInSum)) + (addend - addendInSum);
            var result = (float)sum;
            if (error != 0 && !float.IsInfinity(result))
            {
                var mirrored = (2 * sum) - result;
                var other = (float)mirrored;
                if (other == mirrored && other != result)
                {
                    return (error > 0) == (other > result) ? other : result;
                }
            }

            return result;
        }
    }
}
