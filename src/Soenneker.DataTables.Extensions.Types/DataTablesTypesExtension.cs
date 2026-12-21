using System.Diagnostics.CodeAnalysis;
using Soenneker.DataTables.Attributes.Column;
using Soenneker.DataTables.Dtos.Column;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Soenneker.DataTables.Extensions.Types;

/// <summary>
/// A collection of helpful Type extension methods relating to DataTable.js
/// </summary>
public static class DataTablesTypesExtension
{
    private static readonly ConditionalWeakTable<Type, (object Data, DataTableColumnAttribute? Attribute)[]> _metadata = new();

    /// <summary>
    /// Converts the public instance properties of a type into a list of <see cref="DataTableColumn"/> objects
    /// for use with DataTables.js, using the <see cref="JsonPropertyNameAttribute"/> if present.
    /// </summary>
    /// <param name="type">The type to reflect and extract column names from.</param>
    /// <returns>
    /// A list of <see cref="DataTableColumn"/> where each column corresponds to a public property that is not marked with <see cref="JsonIgnoreAttribute"/>.
    /// The column name will use the value of <see cref="JsonPropertyNameAttribute"/> if present, or fall back to a camelCase version of the property name.
    /// </returns>
    /// <example>
    /// For a class:
    /// <code>
    /// public class Contact
    /// {
    ///     [JsonPropertyName("full_name")]
    ///     public string Name { get; set; }
    ///
    ///     public string Email { get; set; }
    ///
    ///     [JsonIgnore]
    ///     public string InternalId { get; set; }
    /// }
    /// </code>
    /// The result will contain two columns: "full_name" and "email".
    /// </example>
    public static List<DataTableColumn> ToDataTableColumns([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] this Type type)
    {
        if (!_metadata.TryGetValue(type, out var metadata))
        {
            metadata = ReadMetadata(type);
            _metadata.AddOrUpdate(type, metadata);
        }

        var columns = new List<DataTableColumn>(metadata.Length);
        CollectionsMarshal.SetCount(columns, metadata.Length);
        Span<DataTableColumn> destination = CollectionsMarshal.AsSpan(columns);
        for (int i = 0; i < metadata.Length; i++)
        {
            (object data, DataTableColumnAttribute? colAttr) = metadata[i];
            var column = new DataTableColumn { Data = colAttr is null ? data : CopyValue(data) };

            if (colAttr != null)
            {
                column.Title = colAttr.Title;
                column.Width = colAttr.Width;
                column.ClassName = colAttr.ClassName;
                column.CellType = colAttr.CellType;
                column.ContentPadding = colAttr.ContentPadding;
                column.DefaultContent = colAttr.DefaultContent;
                column.Name = colAttr.Name;
                column.OrderData = CopyValue(colAttr.OrderData);
                column.OrderDataType = colAttr.OrderDataType;
                column.OrderSequence = colAttr.OrderSequence is null ? null : new List<string>(colAttr.OrderSequence);
                column.Type = colAttr.Type;
                column.Footer = colAttr.Footer;
                column.AriaTitle = colAttr.AriaTitle;
                column.Visible = colAttr.Visible;
                column.Searchable = colAttr.Searchable;
                column.Orderable = colAttr.Orderable;

                if (colAttr.ResponsivePriority != -1)
                    column.ResponsivePriority = colAttr.ResponsivePriority;

                if (colAttr.Order != -1)
                    column.Order = colAttr.Order;
            }

            destination[i] = column;
        }

        return columns;
    }

    private static object? CopyValue(object? value)
    {
        if (value is not Array array)
            return value;

        var copy = (Array)array.Clone();
        if (copy is object[] items)
        {
            for (int i = 0; i < items.Length; i++)
                if (items[i] is Array nested)
                    items[i] = CopyValue(nested)!;
        }
        return copy;
    }

    private static (object Data, DataTableColumnAttribute? Attribute)[] ReadMetadata(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type)
    {
        PropertyInfo[] properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var columns = new (object Data, DataTableColumnAttribute? Attribute)[properties.Length];
        int count = 0;

        long previousOrder = long.MinValue;
        bool needsSort = false;

        foreach (PropertyInfo prop in properties)
        {
            if (prop.GetMethod is null || prop.GetIndexParameters().Length != 0)
                continue;

            if (!prop.GetMethod.IsPublic && !prop.IsDefined(typeof(JsonIncludeAttribute), inherit: true))
                continue;

            JsonIgnoreAttribute? ignoreAttribute = prop.GetCustomAttribute<JsonIgnoreAttribute>();

            if (ignoreAttribute is not null && ignoreAttribute.Condition != JsonIgnoreCondition.Never)
                continue;

            var colAttr = prop.GetCustomAttribute<DataTableColumnAttribute>();

            object data = colAttr?.Data ?? prop.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? JsonNamingPolicy.CamelCase.ConvertName(prop.Name);
            long order = DisplayOrder(colAttr);
            needsSort |= order < previousOrder;
            previousOrder = order;
            columns[count++] = (data, colAttr);
        }

        if (count != columns.Length)
            Array.Resize(ref columns, count);

        if (!needsSort)
            return columns;

        if (count > 32)
            return columns.OrderBy(static c => DisplayOrder(c.Attribute)).ToArray();

        // Keep declaration order for equal priorities without allocating a sort buffer.
        for (int i = 1; i < count; i++)
        {
            var current = columns[i];
            long order = DisplayOrder(current.Attribute);
            int j = i;
            while (j > 0 && DisplayOrder(columns[j - 1].Attribute) > order)
            {
                columns[j] = columns[j - 1];
                j--;
            }

            columns[j] = current;
        }

        return columns;
    }

    private static long DisplayOrder(DataTableColumnAttribute? attribute) =>
        attribute is { Order: not -1 } ? attribute.Order : long.MaxValue;
}
