namespace CulinarySocial.Application.Common.Models;

/// <summary>Сторінка списку — формат зі специфікації: { items, page, pageSize, totalCount }.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public static class Paging
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 48; // ділиться на 2, 3 і 4 колонки сітки

    public static int Skip(int page, int pageSize) => (page - 1) * pageSize;
}
