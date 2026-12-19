// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard;

internal sealed class SvgPathReader
{
    private const int LinesPerCurve = 16;
    private const float LargestArcStep = MathF.PI / 32;

    private readonly List<IconSubpath> _subpaths;
    private SvgPathScanner _scanner;
    private Vector2 _current;
    private Vector2 _start;
    private Vector2 _lastControl;
    private bool _isAfterCurve;

    private SvgPathReader(string data, List<IconSubpath> subpaths)
    {
        _scanner = new SvgPathScanner(data);
        _subpaths = subpaths;
    }

    public static bool TryRead(
        string data,
        List<IconSubpath> subpaths,
        out string problem)
    {
        var reader = new SvgPathReader(data, subpaths);
        return reader.TryReadCommands(out problem);
    }

    private bool TryReadCommands(out string problem)
    {
        problem = string.Empty;
        var command = '\0';
        while (_scanner.HasMore())
        {
            if (_scanner.TryReadCommand(out var next))
            {
                command = next;
            }
            else if (command is '\0' or 'Z' or 'z')
            {
                problem = "has numbers where a command should be";
                return false;
            }

            if (!IsKnown(command))
            {
                problem = $"has the command '{command}', and only M, L, H, V, C, S, A and Z are read";
                return false;
            }

            if (!TryRun(command))
            {
                problem = $"ends in the middle of the command '{command}'";
                return false;
            }

            command = command switch
            {
                'M' => 'L',
                'm' => 'l',
                _ => command
            };
        }

        return true;
    }

    private static bool IsKnown(char command)
    {
        return char.ToUpperInvariant(command) is 'M' or 'L' or 'H' or 'V' or 'C' or 'S' or 'A' or 'Z';
    }

    private bool TryRun(char command)
    {
        var origin = char.IsAsciiLetterLower(command) ? _current : Vector2.Zero;
        var wasAfterCurve = _isAfterCurve;
        _isAfterCurve = false;
        return char.ToUpperInvariant(command) switch
        {
            'M' => TryMove(origin),
            'L' => TryLine(origin),
            'H' => TryHorizontalLine(origin),
            'V' => TryVerticalLine(origin),
            'C' => TryCurve(origin),
            'S' => TrySmoothCurve(origin, wasAfterCurve),
            'A' => TryArc(origin),
            _ => Close()
        };
    }

    private bool TryMove(Vector2 origin)
    {
        if (!TryReadPoint(origin, out var to))
        {
            return false;
        }

        var subpath = new IconSubpath();
        subpath.Points.Add(to);
        _subpaths.Add(subpath);
        _current = to;
        _start = to;
        return true;
    }

    private bool TryLine(Vector2 origin)
    {
        if (!TryReadPoint(origin, out var to))
        {
            return false;
        }

        AddLine(to);
        return true;
    }

    private bool TryHorizontalLine(Vector2 origin)
    {
        if (!_scanner.TryReadNumber(out var x))
        {
            return false;
        }

        AddLine(new Vector2(origin.X + x, _current.Y));
        return true;
    }

    private bool TryVerticalLine(Vector2 origin)
    {
        if (!_scanner.TryReadNumber(out var y))
        {
            return false;
        }

        AddLine(new Vector2(_current.X, origin.Y + y));
        return true;
    }

    private bool TryCurve(Vector2 origin)
    {
        if (!TryReadPoint(origin, out var firstControl) || !TryReadPoint(origin, out var secondControl) || !TryReadPoint(origin, out var to))
        {
            return false;
        }

        AddCurve(firstControl, secondControl, to);
        return true;
    }

    private bool TrySmoothCurve(Vector2 origin, bool wasAfterCurve)
    {
        if (!TryReadPoint(origin, out var secondControl) || !TryReadPoint(origin, out var to))
        {
            return false;
        }

        var firstControl = wasAfterCurve ? _current + (_current - _lastControl) : _current;
        AddCurve(firstControl, secondControl, to);
        return true;
    }

    private bool TryArc(Vector2 origin)
    {
        if (!_scanner.TryReadNumber(out var radiusX) || !_scanner.TryReadNumber(out var radiusY) || !_scanner.TryReadNumber(out var turnDegrees))
        {
            return false;
        }

        if (!_scanner.TryReadFlag(out var isLarge) || !_scanner.TryReadFlag(out var isClockwise) || !TryReadPoint(origin, out var to))
        {
            return false;
        }

        var arc = new SvgArc
        {
            From = _current,
            To = to,
            Radii = new Vector2(MathF.Abs(radiusX), MathF.Abs(radiusY)),
            TurnRadians = float.DegreesToRadians(turnDegrees),
            IsLarge = isLarge,
            IsClockwise = isClockwise
        };
        AddArc(arc);
        return true;
    }

    private bool Close()
    {
        if (_subpaths.Count > 0)
        {
            _subpaths[^1].IsClosed = true;
        }

        _current = _start;
        return true;
    }

    private bool TryReadPoint(Vector2 origin, out Vector2 point)
    {
        point = origin;
        if (!_scanner.TryReadNumber(out var x) || !_scanner.TryReadNumber(out var y))
        {
            return false;
        }

        point = origin + new Vector2(x, y);
        return true;
    }

    private void AddLine(Vector2 to)
    {
        if (_subpaths.Count == 0 || _subpaths[^1].IsClosed)
        {
            var subpath = new IconSubpath();
            subpath.Points.Add(_current);
            _subpaths.Add(subpath);
        }

        _subpaths[^1].Points.Add(to);
        _current = to;
    }

    private void AddCurve(
        Vector2 firstControl,
        Vector2 secondControl,
        Vector2 to)
    {
        var from = _current;
        for (var line = 1; line <= LinesPerCurve; line++)
        {
            var along = (float)line / LinesPerCurve;
            var fromStart = Vector2.Lerp(from, firstControl, along);
            var betweenControls = Vector2.Lerp(firstControl, secondControl, along);
            var toEnd = Vector2.Lerp(secondControl, to, along);
            var firstHalf = Vector2.Lerp(fromStart, betweenControls, along);
            var secondHalf = Vector2.Lerp(betweenControls, toEnd, along);
            AddLine(Vector2.Lerp(firstHalf, secondHalf, along));
        }

        _current = to;
        _lastControl = secondControl;
        _isAfterCurve = true;
    }

    private void AddArc(in SvgArc arc)
    {
        if (arc.From == arc.To)
        {
            return;
        }

        if (arc.Radii.X == 0 || arc.Radii.Y == 0)
        {
            AddLine(arc.To);
            return;
        }

        var (sine, cosine) = MathF.SinCos(arc.TurnRadians);
        var halfBack = (arc.From - arc.To) / 2;
        var turnedHalfBack = new Vector2((cosine * halfBack.X) + (sine * halfBack.Y), (cosine * halfBack.Y) - (sine * halfBack.X));
        var tooSmall = MathF.Sqrt(Vector2.Dot(turnedHalfBack / arc.Radii, turnedHalfBack / arc.Radii));
        var radii = arc.Radii * MathF.Max(1, tooSmall);
        var acrossRadii = new Vector2(radii.X * turnedHalfBack.Y, radii.Y * turnedHalfBack.X);
        var room = (radii.X * radii.X * radii.Y * radii.Y) - Vector2.Dot(acrossRadii, acrossRadii);
        var centerDistance = MathF.Sqrt(MathF.Max(0, room / Vector2.Dot(acrossRadii, acrossRadii)));
        var side = arc.IsLarge == arc.IsClockwise ? -1 : 1;
        var turnedCenter = new Vector2(acrossRadii.X / radii.Y, -acrossRadii.Y / radii.X) * centerDistance * side;
        var center = ((arc.From + arc.To) / 2) + new Vector2((cosine * turnedCenter.X) - (sine * turnedCenter.Y), (sine * turnedCenter.X) + (cosine * turnedCenter.Y));
        var fromOnCircle = (turnedHalfBack - turnedCenter) / radii;
        var toOnCircle = (-turnedHalfBack - turnedCenter) / radii;
        var startAngle = MathF.Atan2(fromOnCircle.Y, fromOnCircle.X);
        var sweep = MathF.Atan2(toOnCircle.Y, toOnCircle.X) - startAngle;
        if (arc.IsClockwise && sweep < 0)
        {
            sweep += MathF.Tau;
        }
        else if (!arc.IsClockwise && sweep > 0)
        {
            sweep -= MathF.Tau;
        }

        var lineCount = (int)MathF.Ceiling(MathF.Abs(sweep) / LargestArcStep);
        for (var line = 1; line < lineCount; line++)
        {
            var (angleSine, angleCosine) = MathF.SinCos(startAngle + (sweep * line / lineCount));
            var onEllipse = new Vector2(radii.X * angleCosine, radii.Y * angleSine);
            AddLine(center + new Vector2((cosine * onEllipse.X) - (sine * onEllipse.Y), (sine * onEllipse.X) + (cosine * onEllipse.Y)));
        }

        AddLine(arc.To);
    }
}
