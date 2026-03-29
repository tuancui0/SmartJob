
using api.DTOs.Paging;

namespace api.DTOs.Admin
{
    public class AdminEmployerQueryParams : PagingQueryParams
    {
        public string? Search { get; set; }
        public string? SortBy { get; set; }
    }
}