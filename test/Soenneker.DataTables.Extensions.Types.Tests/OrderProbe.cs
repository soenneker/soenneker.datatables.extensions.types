using Soenneker.DataTables.Attributes.Column;

namespace Soenneker.DataTables.Extensions.Types.Tests;

internal sealed class OrderProbe
{
    public int First { get; set; }
    [DataTableColumn(Order = 0)]
    public int Second { get; set; }
    [DataTableColumn(Order = 0)]
    public int Third { get; set; }
    public int Last { get; set; }
}
