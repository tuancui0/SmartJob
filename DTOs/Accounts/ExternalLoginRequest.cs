namespace api.DTOs.Accounts
{
    public class ExternalLoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string UserName {get;set;}=string.Empty;
        public string Provider { get; set; } = "Google";
         public string Role { get; set; } = "Candidate";
    }
}