namespace api.DTOs.Accounts
{
    public class UserQueryParams
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string Role { get; set; }
        public string Search { get; set; }
        public string SortBy { get; set; } = "CreatedAt";
        public bool SortDesc { get; set; } = true;
        public bool? EmailConfirmed { get; set; }
        public DateTime? CreatedFrom { get; set; }
        public DateTime? CreatedTo { get; set; }
    }
}