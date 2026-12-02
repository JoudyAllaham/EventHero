namespace EventHero.Application.Common;

// One page of a long list, plus what the screen needs to show "Page 2 of 7"
public class PagedResult<T>
{
    public IList<T> Items { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
