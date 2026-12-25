// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static class TrialStepping
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void StepSix(
        Span<float> a,
        Span<float> b,
        Span<float> c,
        Span<float> d,
        Span<float> e,
        Span<float> f)
    {
        for (var i = 0; i < a.Length; i++)
        {
            a[i] += 1;
            b[i] += 1;
            c[i] += 1;
            d[i] += 1;
            e[i] += 1;
            f[i] += 1;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void StepTwelve(
        Span<float> a,
        Span<float> b,
        Span<float> c,
        Span<float> d,
        Span<float> e,
        Span<float> f,
        Span<float> g,
        Span<float> h,
        Span<float> k,
        Span<float> l,
        Span<float> m,
        Span<float> n)
    {
        for (var i = 0; i < a.Length; i++)
        {
            a[i] += 1;
            b[i] += 1;
            c[i] += 1;
            d[i] += 1;
            e[i] += 1;
            f[i] += 1;
            g[i] += 1;
            h[i] += 1;
            k[i] += 1;
            l[i] += 1;
            m[i] += 1;
            n[i] += 1;
        }
    }
}
