// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework.Generators;

internal sealed class StateLayoutBuilder
{
    private const string MarkName = "bottlenoselabs.Dna.Framework.NotStateAttribute";
    private const string EntityName = "bottlenoselabs.Dna.Framework.Entity";
    private const string PoolHandleName = "bottlenoselabs.Dna.Framework.Handle<T>";
    private const int SequentialLayoutKind = 0;

    private readonly int _pointerBytes;
    private readonly List<int> _ranges = [];
    private readonly List<int> _entityOffsets = [];
    private readonly StringBuilder _fields = new();
    private string? _problem;

    private StateLayoutBuilder(int pointerBytes)
    {
        _pointerBytes = pointerBytes;
    }

    public static StateLayout Create(INamedTypeSymbol type)
    {
        if (IsMarked(type))
        {
            return new StateLayout(
                false,
                "0",
                "[]",
                "[]",
                string.Empty,
                null);
        }

        var (sizeBytes, ranges, entityOffsets, fields, problem) = Build(type, 8);
        var (sizeBytesInBrowser, rangesInBrowser, entityOffsetsInBrowser, _, _) = Build(type, 4);
        return new StateLayout(
            true,
            Choose(sizeBytesInBrowser, sizeBytes),
            Choose(rangesInBrowser, ranges),
            Choose(entityOffsetsInBrowser, entityOffsets),
            fields,
            problem);
    }

    private static (string SizeBytes, string Ranges, string EntityOffsets, string Fields, string? Problem) Build(INamedTypeSymbol type, int pointerBytes)
    {
        var builder = new StateLayoutBuilder(pointerBytes);
        var (sizeBytes, _) = builder.AddStruct(
            type,
            0,
            true,
            string.Empty);
        return (sizeBytes.ToString(CultureInfo.InvariantCulture), WriteList(builder._ranges), WriteList(builder._entityOffsets), builder._fields.ToString(), builder._problem);
    }

    private static string WriteList(List<int> numbers)
    {
        return "[" + string.Join(", ", numbers) + "]";
    }

    private static string Choose(string with4BytePointers, string with8BytePointers)
    {
        return with4BytePointers == with8BytePointers ? with8BytePointers : $"nint.Size == 4 ? {with4BytePointers} : {with8BytePointers}";
    }

    private (int SizeBytes, int Alignment) Add(
        ITypeSymbol type,
        int offset,
        bool isState,
        string path)
    {
        if (type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer
            || type.SpecialType is SpecialType.System_IntPtr or SpecialType.System_UIntPtr)
        {
            if (isState)
            {
                _problem ??= path;
            }

            return (_pointerBytes, _pointerBytes);
        }

        if (type is INamedTypeSymbol { EnumUnderlyingType: { } underlying })
        {
            if (isState)
            {
                AddEnumValues(type);
            }

            return Add(
                underlying,
                offset,
                isState,
                path);
        }

        var sizeBytes = GetPrimitiveBytes(type);
        if (sizeBytes > 0)
        {
            if (isState)
            {
                AddRange(offset, sizeBytes);
                _fields.Append(path).Append(':').Append(type.ToDisplayString()).Append(';');
            }

            return (sizeBytes, sizeBytes);
        }

        if (type is INamedTypeSymbol { IsValueType: true } named)
        {
            if (isState && type.ToDisplayString() == EntityName)
            {
                _entityOffsets.Add(offset);
            }

            return AddStruct(
                named,
                offset,
                isState && !IsMarked(type),
                path);
        }

        _problem ??= path;
        return (_pointerBytes, _pointerBytes);
    }

    private (int SizeBytes, int Alignment) AddStruct(
        INamedTypeSymbol type,
        int offset,
        bool isState,
        string path)
    {
        var items = ArrayFixedItems.Get(type);
        if (items != null)
        {
            return AddArray(
                type,
                items,
                offset,
                isState,
                path);
        }

        var length = GetInlineArrayLength(type);
        var end = 0;
        var alignment = 1;
        var fields = type.GetMembers().OfType<IFieldSymbol>().Where(static x => !x.IsStatic && !x.IsConst);
        foreach (var field in fields)
        {
            var fieldPath = path.Length == 0 ? GetName(field) : path + "." + GetName(field);
            var isFieldState = isState && !IsMarked(field);
            var fieldAlignment = GetAlignment(field.Type);
            var start = AlignUp(end, fieldAlignment);
            end = start + AddItems(
                field.Type,
                length,
                offset + start,
                isFieldState,
                fieldPath);
            alignment = Math.Max(alignment, fieldAlignment);
            if (field.IsFixedSizeBuffer || field.Name is "_dummy" or "_dummyPrimitive")
            {
                _problem ??= fieldPath;
            }
        }

        if (IsFromDotNet(type) || !IsSequential(type) || (isState && IsPoolHandle(type)))
        {
            _problem ??= path.Length == 0 ? type.Name : path;
        }

        return (Math.Max(AlignUp(end, alignment), 1), alignment);
    }

    private (int SizeBytes, int Alignment) AddArray(
        INamedTypeSymbol type,
        ArrayFixedItems items,
        int offset,
        bool isState,
        string path)
    {
        var itemPath = path.Length == 0 ? type.Name : path;
        if (!IsSequential(type))
        {
            _problem ??= itemPath;
        }

        var sizeBytes = AddItems(
            items.Type,
            items.Length,
            offset,
            isState,
            itemPath);
        return (Math.Max(sizeBytes, 1), GetAlignment(items.Type));
    }

    private int AddItems(
        ITypeSymbol type,
        int length,
        int offset,
        bool isState,
        string path)
    {
        if (isState && length != 1)
        {
            _fields.Append(length).Append('*');
        }

        var sizeBytes = 0;
        var lengthWithOneItem = 0;
        for (var i = 0; i < length; i++)
        {
            var (itemBytes, _) = Add(
                type,
                offset + sizeBytes,
                isState,
                path);
            sizeBytes += itemBytes;
            if (i == 0)
            {
                lengthWithOneItem = _fields.Length;
            }

            _fields.Length = lengthWithOneItem;
        }

        return sizeBytes;
    }

    private void AddEnumValues(ITypeSymbol type)
    {
        var values = type.GetMembers().OfType<IFieldSymbol>().Where(static x => x.IsConst);
        foreach (var value in values)
        {
            _fields.Append(value.Name).Append('=').Append(Convert.ToString(value.ConstantValue, CultureInfo.InvariantCulture)).Append(';');
        }
    }

    private void AddRange(int offset, int sizeBytes)
    {
        var last = _ranges.Count - 1;
        if (last > 0 && _ranges[last - 1] + _ranges[last] == offset)
        {
            _ranges[last] += sizeBytes;
            return;
        }

        _ranges.Add(offset);
        _ranges.Add(sizeBytes);
    }

    private int GetAlignment(ITypeSymbol type)
    {
        return new StateLayoutBuilder(_pointerBytes).Add(
            type,
            0,
            false,
            string.Empty).Alignment;
    }

    private static int GetPrimitiveBytes(ITypeSymbol type)
    {
        return type.SpecialType switch
        {
            SpecialType.System_Boolean or SpecialType.System_Byte or SpecialType.System_SByte => 1,
            SpecialType.System_Char or SpecialType.System_Int16 or SpecialType.System_UInt16 => 2,
            SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Single => 4,
            SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Double => 8,
            _ => type.ToDisplayString() == "System.TimeSpan" ? 8 : 0
        };
    }

    private static bool IsMarked(ISymbol symbol)
    {
        return symbol.GetAttributes().Any(static x => x.AttributeClass?.ToDisplayString() == MarkName);
    }

    private static bool IsPoolHandle(INamedTypeSymbol type)
    {
        return type.OriginalDefinition.ToDisplayString() == PoolHandleName;
    }

    private static bool IsFromDotNet(INamedTypeSymbol type)
    {
        var name = type.ContainingNamespace.ToDisplayString();
        return name == "System" || name.StartsWith("System.", StringComparison.Ordinal);
    }

    private static bool IsSequential(INamedTypeSymbol type)
    {
        var layout = GetAttribute(type, "System.Runtime.InteropServices.StructLayoutAttribute");
        return layout == null || (layout.NamedArguments.IsEmpty && GetNumber(layout) == SequentialLayoutKind);
    }

    private static int GetInlineArrayLength(INamedTypeSymbol type)
    {
        var inlineArray = GetAttribute(type, "System.Runtime.CompilerServices.InlineArrayAttribute");
        return inlineArray == null ? 1 : GetNumber(inlineArray);
    }

    private static int GetNumber(AttributeData attribute)
    {
        return attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is int number ? number : -1;
    }

    private static AttributeData? GetAttribute(INamedTypeSymbol type, string name)
    {
        return type.GetAttributes().FirstOrDefault(x => x.AttributeClass?.ToDisplayString() == name);
    }

    private static string GetName(IFieldSymbol field)
    {
        var name = field.AssociatedSymbol?.Name ?? field.Name;
        return name.StartsWith("<", StringComparison.Ordinal) ? name.Substring(1, name.IndexOf('>') - 1) : name;
    }

    private static int AlignUp(int value, int alignment)
    {
        return (value + alignment - 1) / alignment * alignment;
    }
}
