// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using System.Text.Json;
using bottlenoselabs.Dna.Engine2D;

namespace bottlenoselabs.Assetyard;

internal static class Map2DCooker
{
    public const string CookedExtension = ".map2d";
    public const int CookedVersion = LargestColumnOrRowCount + 3;
    public const int HeaderSize = (6 * sizeof(int)) + sizeof(ulong);
    public const int EntitySize = sizeof(int) + (2 * sizeof(float));
    public const int LargestColumnOrRowCount = 4096;

    private const string RawExtension = ".map2d.json";
    private const string TilesExtension = ".tiles.json";
    private const char NoTile = ' ';

    private static readonly string[] Shapes =
    [
        "None",
        "Solid",
        "SteepRisingRight",
        "SteepRisingLeft",
        "GentleRisingRightLow",
        "GentleRisingRightHigh",
        "GentleRisingLeftLow",
        "GentleRisingLeftHigh"
    ];

    public static bool IsMap(string path)
    {
        return path.EndsWith(RawExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsTiles(string path)
    {
        return path.EndsWith(TilesExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static string GetCookedPath(string mapPath)
    {
        return mapPath[..^RawExtension.Length] + CookedExtension;
    }

    public static bool IsUpToDate(string mapPath, string cookedPath)
    {
        if (!File.Exists(cookedPath) || !TryGetTilesPath(mapPath, out var tilesPath))
        {
            return false;
        }

        var cookedTime = File.GetLastWriteTimeUtc(cookedPath);
        return cookedTime >= File.GetLastWriteTimeUtc(mapPath)
            && cookedTime >= File.GetLastWriteTimeUtc(tilesPath)
            && HasCookedVersion(cookedPath);
    }

    public static bool Cook(string mapPath, string cookedPath)
    {
        if (!TryReadMap(
            mapPath,
            out var tiles,
            out var tilesBySymbol,
            out var rows,
            out var entities,
            out var rawHash,
            out var problem))
        {
            CookProblems.Write($"assetyard: The map '{mapPath}' {problem}.");
            return false;
        }

        var cooked = Write(
            tiles,
            tilesBySymbol,
            rows,
            entities,
            rawHash);
        File.WriteAllBytes(cookedPath, cooked);
        return true;
    }

    private static bool HasCookedVersion(string cookedPath)
    {
        using var reader = new BinaryReader(File.OpenRead(cookedPath));
        return reader.BaseStream.Length >= HeaderSize && reader.ReadInt32() == CookedVersion;
    }

    private static byte[] Write(
        List<(string Name, int Shape)> tiles,
        Dictionary<char, int> tilesBySymbol,
        List<int[]> rows,
        List<Map2DEntity> entities,
        ulong rawHash)
    {
        var kinds = entities.Select(entity => entity.Kind).Distinct().ToList();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(CookedVersion);
        writer.Write(rows[0].Length);
        writer.Write(rows.Count);
        writer.Write(tiles.Count);
        writer.Write(kinds.Count);
        writer.Write(entities.Count);
        writer.Write(rawHash);
        foreach (var (_, shape) in tiles)
        {
            writer.Write((byte)shape);
        }

        foreach (var row in Enumerable.Reverse(rows))
        {
            foreach (var tile in row)
            {
                writer.Write((ushort)tile);
            }
        }

        for (var tile = 1; tile <= tiles.Count; tile++)
        {
            var symbol = tilesBySymbol.FirstOrDefault(pair => pair.Value == tile).Key;
            writer.Write((ushort)symbol);
        }

        foreach (var entity in entities)
        {
            writer.Write(kinds.IndexOf(entity.Kind));
            writer.Write(entity.X);
            writer.Write(entity.Y);
        }

        foreach (var name in kinds.Concat(tiles.Select(tile => tile.Name)).Select(Encoding.UTF8.GetBytes))
        {
            writer.Write(name.Length);
            writer.Write(name);
        }

        writer.Flush();
        return stream.ToArray();
    }

    private static bool TryReadMap(
        string mapPath,
        out List<(string Name, int Shape)> tiles,
        out Dictionary<char, int> tilesBySymbol,
        out List<int[]> rows,
        out List<Map2DEntity> entities,
        out ulong rawHash,
        out string problem)
    {
        tiles = [];
        tilesBySymbol = [];
        rows = [];
        entities = [];
        if (!TryParse(mapPath, out var document, out rawHash, out problem))
        {
            return false;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                problem = "isn't a JSON object, such as {\"tileSet\": \"Cave.tiles.json\", \"tiles\": {\"#\": \"Wall\"}, \"rows\": [\"# #\", \"###\"]}";
                return false;
            }

            foreach (var property in root.EnumerateObject())
            {
                if (property.Name is not ("tileSet" or "tiles" or "rows" or "entities"))
                {
                    problem = $"has \"{property.Name}\", which it can't have";
                    return false;
                }
            }

            return TryReadTileSet(mapPath, root, tiles, out problem)
                && TryReadSymbols(root, tiles, out tilesBySymbol, out problem)
                && TryReadRows(root, tilesBySymbol, rows, out problem)
                && HasWholeSlopes(tiles, rows, out problem)
                && TryReadEntities(root, rows, entities, out problem);
        }
    }

    private static bool TryReadTileSet(
        string mapPath,
        JsonElement map,
        List<(string Name, int Shape)> tiles,
        out string problem)
    {
        if (!map.TryGetProperty("tileSet", out var name) || name.ValueKind != JsonValueKind.String)
        {
            problem = "needs \"tileSet\", the file that lists its tiles, such as \"Cave.tiles.json\"";
            return false;
        }

        var tilesPath = Path.Combine(Path.GetDirectoryName(mapPath)!, name.GetString()!);
        if (!IsTiles(tilesPath) || !File.Exists(tilesPath))
        {
            problem = $"needs the tile set file '{name.GetString()}' beside it, a file whose name ends with {TilesExtension}";
            return false;
        }

        if (!TryReadTiles(tilesPath, tiles, out var tilesProblem))
        {
            problem = $"has the tile set file '{tilesPath}', which {tilesProblem}";
            return false;
        }

        problem = string.Empty;
        return true;
    }

    private static bool TryReadTiles(
        string tilesPath,
        List<(string Name, int Shape)> tiles,
        out string problem)
    {
        if (!TryParse(tilesPath, out var document, out _, out problem))
        {
            return false;
        }

        using (document)
        {
            var root = document.RootElement;
            const string Example = "such as {\"tiles\": [{\"name\": \"Wall\", \"shape\": \"Solid\"}, {\"name\": \"Grass\"}]}";
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("tiles", out var list) ||
                list.ValueKind != JsonValueKind.Array ||
                list.GetArrayLength() is 0 or > ushort.MaxValue)
            {
                problem = $"needs \"tiles\", a list of the tiles in the order of their image, {Example}";
                return false;
            }

            foreach (var tile in list.EnumerateArray())
            {
                if (tile.ValueKind != JsonValueKind.Object ||
                    !tile.TryGetProperty("name", out var nameValue) ||
                    nameValue.ValueKind != JsonValueKind.String ||
                    string.IsNullOrEmpty(nameValue.GetString()))
                {
                    problem = $"has a tile without a \"name\", {Example}";
                    return false;
                }

                var name = nameValue.GetString()!;
                if (tiles.Exists(other => other.Name == name))
                {
                    problem = $"has the tile \"{name}\" twice";
                    return false;
                }

                var shape = 0;
                if (tile.TryGetProperty("shape", out var shapeValue))
                {
                    shape = shapeValue.ValueKind == JsonValueKind.String ? Array.IndexOf(Shapes, shapeValue.GetString()) : -1;
                }

                if (shape < 0)
                {
                    problem = $"has the tile \"{name}\" with a \"shape\" that isn't one of {string.Join(", ", Shapes)}";
                    return false;
                }

                tiles.Add((name, shape));
            }

            return true;
        }
    }

    private static bool TryReadSymbols(
        JsonElement map,
        List<(string Name, int Shape)> tiles,
        out Dictionary<char, int> tilesBySymbol,
        out string problem)
    {
        tilesBySymbol = new Dictionary<char, int> { [NoTile] = 0 };
        problem = string.Empty;
        if (!map.TryGetProperty("tiles", out var symbols) || symbols.ValueKind != JsonValueKind.Object)
        {
            problem = "needs \"tiles\", the tile that each character in its rows is, such as {\"#\": \"Wall\"}";
            return false;
        }

        foreach (var symbol in symbols.EnumerateObject())
        {
            if (symbol.Name.Length != 1 || symbol.Name[0] == NoTile)
            {
                problem = $"has \"{symbol.Name}\" in \"tiles\", which isn't one character other than a space, which is no tile";
                return false;
            }

            var name = symbol.Value.ValueKind == JsonValueKind.String ? symbol.Value.GetString() : null;
            var tile = tiles.FindIndex(other => other.Name == name) + 1;
            if (tile == 0)
            {
                problem = $"has the tile {symbol.Value.GetRawText()} for \"{symbol.Name}\", which its tile set doesn't have: it has {string.Join(", ", tiles.Select(other => other.Name))}";
                return false;
            }

            if (!tilesBySymbol.TryAdd(symbol.Name[0], tile))
            {
                problem = $"has \"{symbol.Name}\" twice in \"tiles\"";
                return false;
            }
        }

        return true;
    }

    private static bool TryReadRows(
        JsonElement map,
        Dictionary<char, int> tilesBySymbol,
        List<int[]> rows,
        out string problem)
    {
        problem = string.Empty;
        if (!map.TryGetProperty("rows", out var list) ||
            list.ValueKind != JsonValueKind.Array ||
            list.GetArrayLength() is 0 or > LargestColumnOrRowCount)
        {
            problem = $"needs \"rows\", from 1 to {LargestColumnOrRowCount} rows of tiles, from the top down, such as [\"# #\", \"###\"]";
            return false;
        }

        foreach (var value in list.EnumerateArray())
        {
            var number = rows.Count + 1;
            var row = value.ValueKind == JsonValueKind.String ? value.GetString()! : string.Empty;
            if (row.Length is 0 or > LargestColumnOrRowCount)
            {
                problem = $"has a row {number} that isn't from 1 to {LargestColumnOrRowCount} characters";
                return false;
            }

            if (rows.Count > 0 && row.Length != rows[0].Length)
            {
                problem = $"has a row {number} of {row.Length} characters, and the rows above it have {rows[0].Length}";
                return false;
            }

            var tiles = new int[row.Length];
            for (var column = 0; column < row.Length; column++)
            {
                if (!tilesBySymbol.TryGetValue(row[column], out tiles[column]))
                {
                    problem = $"has '{row[column]}' in row {number}, character {column + 1}, which \"tiles\" doesn't have";
                    return false;
                }
            }

            rows.Add(tiles);
        }

        return true;
    }

    private static bool HasWholeSlopes(
        List<(string Name, int Shape)> tiles,
        List<int[]> rows,
        out string problem)
    {
        problem = string.Empty;
        var rightLow = Array.IndexOf(Shapes, "GentleRisingRightLow");
        var rightHigh = Array.IndexOf(Shapes, "GentleRisingRightHigh");
        var leftLow = Array.IndexOf(Shapes, "GentleRisingLeftLow");
        var leftHigh = Array.IndexOf(Shapes, "GentleRisingLeftHigh");
        for (var row = 0; row < rows.Count; row++)
        {
            var shapes = rows[row].Select(tile => tile == 0 ? 0 : tiles[tile - 1].Shape).ToArray();
            for (var column = 0; column < shapes.Length; column++)
            {
                var before = column > 0 ? shapes[column - 1] : 0;
                var after = column < shapes.Length - 1 ? shapes[column + 1] : 0;
                var shape = shapes[column];
                var isHalf = (shape == rightLow && after != rightHigh)
                    || (shape == rightHigh && before != rightLow)
                    || (shape == leftHigh && after != leftLow)
                    || (shape == leftLow && before != leftHigh);
                if (isHalf)
                {
                    problem = $"has half of a gentle slope in row {row + 1}, character {column + 1}: its low tile and its high tile go side by side";
                    return false;
                }
            }
        }

        return true;
    }

    private static bool TryReadEntities(
        JsonElement map,
        List<int[]> rows,
        List<Map2DEntity> entities,
        out string problem)
    {
        problem = string.Empty;
        if (!map.TryGetProperty("entities", out var list))
        {
            return true;
        }

        const string Example = "such as {\"kind\": \"Player\", \"x\": 2.5, \"y\": 1}";
        if (list.ValueKind != JsonValueKind.Array)
        {
            problem = $"has \"entities\" that isn't a list, {Example}";
            return false;
        }

        foreach (var value in list.EnumerateArray())
        {
            var number = entities.Count + 1;
            if (!TryReadEntity(value, out var entity))
            {
                problem = $"has an entity {number} that isn't only a kind and a place, {Example}";
                return false;
            }

            var isInMap = entity.X >= 0 && entity.X <= rows[0].Length && entity.Y >= 0 && entity.Y <= rows.Count;
            if (!isInMap)
            {
                problem = $"has an entity {number} at {entity.X}, {entity.Y}, outside its {rows[0].Length} columns and {rows.Count} rows";
                return false;
            }

            entities.Add(entity);
        }

        return true;
    }

    private static bool TryReadEntity(JsonElement value, out Map2DEntity entity)
    {
        entity = default;
        if (value.ValueKind != JsonValueKind.Object ||
            value.EnumerateObject().Count() != 3 ||
            !value.TryGetProperty("kind", out var kind) ||
            !value.TryGetProperty("x", out var x) ||
            !value.TryGetProperty("y", out var y))
        {
            return false;
        }

        if (kind.ValueKind != JsonValueKind.String ||
            string.IsNullOrEmpty(kind.GetString()) ||
            x.ValueKind != JsonValueKind.Number ||
            y.ValueKind != JsonValueKind.Number)
        {
            return false;
        }

        entity = new Map2DEntity(kind.GetString()!, x.GetSingle(), y.GetSingle());
        return true;
    }

    private static bool TryGetTilesPath(string mapPath, out string tilesPath)
    {
        tilesPath = string.Empty;
        if (!TryParse(mapPath, out var document, out _, out _))
        {
            return false;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("tileSet", out var name) ||
                name.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            tilesPath = Path.Combine(Path.GetDirectoryName(mapPath)!, name.GetString()!);
            return File.Exists(tilesPath);
        }
    }

    private static bool TryParse(
        string path,
        out JsonDocument document,
        out ulong rawHash,
        out string problem)
    {
        problem = string.Empty;
        var raw = File.ReadAllBytes(path);
        rawHash = FileHash.Create(raw);
        try
        {
            using var reader = new StreamReader(new MemoryStream(raw), Encoding.UTF8);
            document = JsonDocument.Parse(reader.ReadToEnd());
            return true;
        }
        catch (JsonException exception)
        {
            document = null!;
            problem = $"isn't JSON: {exception.Message}";
            return false;
        }
    }
}
