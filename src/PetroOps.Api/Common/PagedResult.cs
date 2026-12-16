namespace PetroOps.Api.Common;

public record PagedResult<T>(IReadOnlyList<T> Data, int Page, int PageSize, int Total)
{
    public int TotalPages => (int)Math.Ceiling(Total / (double)PageSize);
}
