// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct CalendarTime
{
    public int Second;
    public int Minute;
    public int Hour;
    public int Day;
    public int MonthsSinceJanuary;
    public int YearsSince1900;
    public int DayOfWeek;
    public int DayOfYear;
    public int IsDaylightSaving;
    public nint SecondsFromUtc;
    public nint TimeZoneName;
    public int NanosecondsInBrowser;
}
