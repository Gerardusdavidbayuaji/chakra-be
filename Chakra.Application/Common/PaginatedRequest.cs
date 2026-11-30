using Gridify;

namespace Chakra.Application.Common;

// Query string: ?page=1&size=20&filters=status=Active&sort=createdAt desc (sintaks Gridify)
public class PaginatedRequest
{
    public const int DefaultSize = 10;
    public const int MaxSize = 100;

    public int? Page { get; set; }
    public int? Size { get; set; }
    public string? Filters { get; set; }
    public string? Sort { get; set; }

    public GridifyQuery ToGridifyQuery() => new()
    {
        Page = Page is null or < 1 ? 1 : Page.Value,
        PageSize = Size is null or < 1 ? DefaultSize : Math.Min(Size.Value, MaxSize),
        Filter = Filters,
        OrderBy = Sort
    };
}

public class PaginatedResult<T>
{
    public IEnumerable<T> Data { get; set; } = new List<T>();
    public int Count { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}
