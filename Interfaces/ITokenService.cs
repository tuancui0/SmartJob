using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Models;

namespace api.Interfaces
{
    public interface ITokenService
    {
        Task<string> CreateAccessTokenAsync(User user);
        string GenerateRefreshToken();              
        Task<(string AccessToken, string RefreshToken)> GenerateTokensAsync(User user);
        Task<User?> ValidateRefreshTokenAsync(string refreshToken);
        Task RevokeRefreshTokenAsync(User user);
    }
}