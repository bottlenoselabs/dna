// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;

namespace bottlenoselabs.Assetyard;

internal struct SvgPathScanner
{
    private readonly string _data;
    private int _position;

    public SvgPathScanner(string data)
    {
        _data = data;
        _position = 0;
    }

    public bool HasMore()
    {
        SkipSeparators();
        return _position < _data.Length;
    }

    public bool TryReadCommand(out char command)
    {
        SkipSeparators();
        command = _position < _data.Length ? _data[_position] : '\0';
        if (!char.IsAsciiLetter(command))
        {
            return false;
        }

        _position++;
        return true;
    }

    public bool TryReadNumber(out float number)
    {
        SkipSeparators();
        var start = _position;
        if (_position < _data.Length && _data[_position] is '+' or '-')
        {
            _position++;
        }

        SkipDigits();
        if (_position < _data.Length && _data[_position] == '.')
        {
            _position++;
            SkipDigits();
        }

        return float.TryParse(
            _data.AsSpan(start, _position - start),
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out number);
    }

    public bool TryReadFlag(out bool flag)
    {
        SkipSeparators();
        var character = _position < _data.Length ? _data[_position] : '\0';
        flag = character == '1';
        if (character is not ('0' or '1'))
        {
            return false;
        }

        _position++;
        return true;
    }

    private void SkipSeparators()
    {
        while (_position < _data.Length && (char.IsWhiteSpace(_data[_position]) || _data[_position] == ','))
        {
            _position++;
        }
    }

    private void SkipDigits()
    {
        while (_position < _data.Length && char.IsAsciiDigit(_data[_position]))
        {
            _position++;
        }
    }
}
