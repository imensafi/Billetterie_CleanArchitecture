namespace Billetterie.Application.DTOs
{
    public class PagedResult<T>
    {
        public IReadOnlyList<T> Items { get; set; } = new List<T>();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;

        public PagedResult<TOut> ConvertItems<TOut>(Func<IReadOnlyList<T>, IReadOnlyList<TOut>> convert)
        {
            return new PagedResult<TOut>
            {
                Items = convert(Items),
                Page = Page,
                PageSize = PageSize,
                TotalCount = TotalCount
            };
        }
    }
}
