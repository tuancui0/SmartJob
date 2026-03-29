// DTOs/Paging/PagingQueryParams.cs
namespace api.DTOs.Paging
{
    public class PagingQueryParams
    {
        private const int MaxPageSize = 50;
        private int _pageSize = 10;

        public int Page { get; set; } = 1;

        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = value > MaxPageSize ? MaxPageSize : (value < 1 ? 1 : value);
        }

        public PagingQueryParams()
        {
            Page = 1;
            PageSize = 10;
        }
    }
}