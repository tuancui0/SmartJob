using api.DTOs.Paging;     

namespace api.DTOs.Admin
{
    public class AdminJobQueryParams : PagingQueryParams
    {
        public string? Search { get; set; }
        public string? Status { get; set; }
        public int? EmployerId { get; set; }
        public string? SortBy { get; set; }
    }
}