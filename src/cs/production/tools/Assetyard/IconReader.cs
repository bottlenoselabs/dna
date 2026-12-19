// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace bottlenoselabs.Assetyard;

internal static class IconReader
{
    public const int CanvasSize = 16;

    private const string Canvas = "0 0 16 16";
    private const string None = "none";
    private const string Round = "round";

    public static bool TryRead(
        string path,
        List<IconShape> shapes,
        out string problem)
    {
        XDocument document;
        try
        {
            document = XDocument.Load(path);
        }
        catch (XmlException exception)
        {
            problem = $"isn't XML: {exception.Message}";
            return false;
        }

        var root = document.Root;
        if (root == null || root.Name.LocalName != "svg" || root.Attribute("viewBox")?.Value != Canvas)
        {
            problem = $"isn't an <svg> with a viewBox of '{Canvas}'";
            return false;
        }

        foreach (var element in root.Elements())
        {
            var name = element.Name.LocalName;
            if (name == "title")
            {
                continue;
            }

            if (name != "path")
            {
                problem = $"has a <{name}>, and only <path> is read";
                return false;
            }

            var shape = new IconShape();
            if (!TryReadPath(element, shape, out problem))
            {
                return false;
            }

            shapes.Add(shape);
        }

        problem = string.Empty;
        return true;
    }

    private static bool TryReadPath(
        XElement element,
        IconShape shape,
        out string problem)
    {
        var strokeWidth = 1f;
        var hasStroke = false;
        var data = string.Empty;
        shape.IsFilled = true;
        foreach (var attribute in element.Attributes())
        {
            var value = attribute.Value;
            var name = attribute.Name.LocalName;
            var isRead = name switch
            {
                "d" => true,
                "fill" => true,
                "stroke" => true,
                "stroke-width" => float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out strokeWidth),
                "stroke-linecap" => value == Round,
                "stroke-linejoin" => value == Round,
                _ => false
            };
            if (!isRead)
            {
                problem = $"has {name}=\"{value}\" on a path, and only d, fill, stroke, a stroke-width and round caps and joins are read";
                return false;
            }

            data = name == "d" ? value : data;
            shape.IsFilled = name == "fill" ? value != None : shape.IsFilled;
            hasStroke = name == "stroke" ? value != None : hasStroke;
        }

        shape.StrokeWidth = hasStroke ? strokeWidth : 0;
        if (!SvgPathReader.TryRead(data, shape.Subpaths, out var pathProblem))
        {
            problem = $"has a path that {pathProblem}";
            return false;
        }

        problem = string.Empty;
        return true;
    }
}
