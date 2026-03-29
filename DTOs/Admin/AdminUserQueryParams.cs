// DTOs/Admin/AdminUserQueryParams.cs
using api.DTOs.Paging;

namespace api.DTOs.Admin
{
    public class AdminUserQueryParams : PagingQueryParams
    {
        public string? Search { get; set; }
        public string? Role { get; set; }           // Admin, Employer, Candidate
        public bool? EmailConfirmed { get; set; }
        public bool? IsLocked { get; set; }
        public string? SortBy { get; set; }         // createdat, createdat_desc, fullname
    }
}        