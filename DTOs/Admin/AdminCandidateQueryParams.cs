using api.DTOs.Paging;

namespace api.DTOs.Admin
{
    public class AdminCandidateQueryParams : PagingQueryParams
    {
        public string? Search { get; set; }
        public string? SortBy { get; set; }
    }
}