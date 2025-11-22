namespace Pharma.Identity.Application.Common.Models;

public class pPagination<T>(IEnumerable<T> data, int totalCount, int pageNumber, int pageSize)
{
    public IEnumerable<T> Data { get; set; } = data;

    public int CurrentPageNumber { get; set; } = pageNumber;

    public int PageSize { get; set; } = pageSize;

    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
    
    public int TotalCount { get; set; } = totalCount;
}