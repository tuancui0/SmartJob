namespace api.DTOs.Accounts
{
    public class AuthResultDTO
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<string>? Errors { get; set; }

        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime AccessTokenExpiration { get; set; }

        public UserInfor? User { get; set; }  // nullable để an toàn

        // Constructor tiện lợi
        public static AuthResultDTO SuccessResult(
            string accessToken,
            string refreshToken,
            DateTime expiration,
            UserInfor user,
            string message = "Thành công")
        {
            return new AuthResultDTO
            {
                Success = true,
                Message = message,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                AccessTokenExpiration = expiration,
                User = user
            };
        }

        public static AuthResultDTO FailureResult(string message, List<string>? errors = null)
        {
            return new AuthResultDTO
            {
                Success = false,
                Message = message,
                Errors = errors ?? new List<string>()
            };
        }
    }
}