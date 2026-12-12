using System.Diagnostics.CodeAnalysis;
using Soenneker.DataTables.Attributes.Column;
using Soenneker.DataTables.Dtos.Column;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Soenneker.DataTables.Extensions.Types;

/// <summary>
/// A collection of helpful Type extension methods relating to DataTable.js
/// </summary>
public static class DataTablesTypesExtension
{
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
        PropertyInfo[] properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var columns = new List<DataTableColumn>(properties.Length);

        bool hasExplicitOrder = false;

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

            var column = new DataTableColumn();

            if (colAttr != null)
            {
                column.Data = colAttr.Data;
                column.Title = colAttr.Title;
                column.Width = colAttr.Width;
                column.ClassName = colAttr.ClassName;
                column.CellType = colAttr.CellType;
                column.ContentPadding = colAttr.ContentPadding;
                column.DefaultContent = colAttr.DefaultContent;
                column.Name = colAttr.Name;
                column.OrderData = colAttr.OrderData;
                column.OrderDataType = colAttr.OrderDataType;
                column.OrderSequence = colAttr.OrderSequence;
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

            if (column.Data == null)
            {
                var jsonProp = prop.GetCustomAttribute<JsonPropertyNameAttribute>();
                column.Data = jsonProp?.Name ?? JsonNamingPolicy.CamelCase.ConvertName(prop.Name);
            }

            hasExplicitOrder |= column.Order != -1;
            columns.Add(column);
        }

        // Sort: columns with explicit order first, then others in declared order
        return hasExplicitOrder ? columns.OrderBy(static c => c.Order == -1 ? long.MaxValue : c.Order).ToList() : columns;
    }
}
