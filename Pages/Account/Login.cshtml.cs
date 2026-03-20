using api.DTOs.Accounts;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace api.Pages.Account
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly AccountService _accountService;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(AccountService accountService, ILogger<LoginModel> logger)
        {
            _accountService = accountService;
            _logger = logger;
        }

        [BindProperty]
        public LoginRequest Input { get; set; } = new();

        public string ErrorMessage { get; set; } = string.Empty;
        public string ReturnUrl { get; set; } = "/";

        public void OnGet(string? returnUrl = null)
        {
            _logger.LogInformation("========== GET Login Page ==========");

            if (!string.IsNullOrEmpty(returnUrl))
            {
                ReturnUrl = returnUrl;
                _logger.LogInformation("Return URL set to: {ReturnUrl}", returnUrl);
            }

            // KHÔNG redirect ở đây, để header xử lý
            _logger.LogInformation("========== END GET Login Page ==========");
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            _logger.LogInformation("========== START Login POST ==========");

            ReturnUrl = returnUrl ?? "/";
            _logger.LogInformation("Return URL: {ReturnUrl}", ReturnUrl);

            var email = Request.Form["Input.Email"].ToString();
            var password = Request.Form["Input.Password"].ToString();

            _logger.LogInformation("Email from form: {Email}", email);
            _logger.LogInformation("Password from form: {Password}", string.IsNullOrEmpty(password) ? "EMPTY" : "PROVIDED");

            Input.Email = email;
            Input.Password = password;

            if (string.IsNullOrEmpty(Input.Email) || string.IsNullOrEmpty(Input.Password))
            {
                _logger.LogWarning("Email or password is empty");
                ErrorMessage = "Vui lòng nhập email và mật khẩu";
                return Page();
            }

            try
            {
                _logger.LogInformation("Attempting login for email: {Email}", Input.Email);

                var response = await _accountService.LoginAsync(Input);

                _logger.LogInformation("Response Success: {Success}, Message: {Message}",
                    response?.Success, response?.Message);

                if (response?.Success == true && response.Data != null)
                {
                    _logger.LogInformation("Login SUCCESSFUL");

                    // Lưu token vào cookie
                    if (!string.IsNullOrEmpty(response.Data.AccessToken))
                    {
                        Response.Cookies.Append("AccessToken", response.Data.AccessToken, new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = true,
                            SameSite = SameSiteMode.Lax,
                            Expires = DateTime.UtcNow.AddDays(7),
                            Path = "/"
                        });
                        _logger.LogInformation("AccessToken saved to cookie");
                    }

                    if (!string.IsNullOrEmpty(response.Data.RefreshToken))
                    {
                        Response.Cookies.Append("RefreshToken", response.Data.RefreshToken, new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = true,
                            SameSite = SameSiteMode.Lax,
                            Expires = DateTime.UtcNow.AddDays(7),
                            Path = "/"
                        });
                        _logger.LogInformation("RefreshToken saved to cookie");
                    }

                    // Xử lý user data
                    UserResponse? user = null;

                    if (response.Data.User != null)
                    {
                        var userJson = JsonSerializer.Serialize(response.Data.User);
                        _logger.LogInformation("User JSON: {UserJson}", userJson);

                        user = JsonSerializer.Deserialize<UserResponse>(userJson);

                        if (user != null)
                        {
                            _logger.LogInformation("User data - ID: {UserId}, Email: {Email}, Role: {Role}",
                                user.Id, user.Email, user.PrimaryRole);

                            var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.Id),
                        new Claim(ClaimTypes.Name, user.Email),
                        new Claim(ClaimTypes.Email, user.Email),
                        new Claim("FullName", user.FullName ?? ""),
                        // QUAN TRỌNG: Lưu AccessToken vào Claim
                        new Claim("AccessToken", response.Data.AccessToken)
                    };

                            foreach (var role in user.Roles ?? new List<string>())
                            {
                                claims.Add(new Claim(ClaimTypes.Role, role));
                                _logger.LogInformation("Added role claim: {Role}", role);
                            }

                            if (user.PrimaryRole == "Employer")
                            {
                                try
                                {
                                    using JsonDocument doc = JsonDocument.Parse(userJson);
                                    if (doc.RootElement.TryGetProperty("profile", out var profileElement) &&
                                        profileElement.ValueKind != JsonValueKind.Null)
                                    {
                                        if (profileElement.TryGetProperty("id", out var idElement))
                                        {
                                            var employerId = idElement.ToString();
                                            claims.Add(new Claim("EmployerId", employerId));
                                            _logger.LogInformation("Added EmployerId from profile: {EmployerId}", employerId);
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogWarning(ex, "Could not extract EmployerId");
                                }
                            }

                            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                            var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

                            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, claimsPrincipal);
                            _logger.LogInformation("User signed in with Cookie Authentication");

                            // Kiểm tra token trong claims sau khi sign in
                            var tokenClaim = claimsPrincipal.FindFirst("AccessToken")?.Value;
                            _logger.LogInformation("Token in claims after sign in: {HasToken}", !string.IsNullOrEmpty(tokenClaim));

                            HttpContext.Session.SetString("CurrentUser", userJson);
                            _logger.LogInformation("User saved to session");
                        }
                        else
                        {
                            _logger.LogError("Failed to deserialize user data");
                        }
                    }
                    else
                    {
                        _logger.LogWarning("User data is null in response");
                    }

                    _logger.LogInformation("Redirecting to home page");
                    return RedirectToPage("/Index");
                }
                else
                {
                    _logger.LogWarning("Login FAILED for email: {Email} - Reason: {Message}",
                        Input.Email, response?.Message ?? "Unknown error");

                    if (response?.Errors != null && response.Errors.Any())
                    {
                        foreach (var error in response.Errors)
                        {
                            _logger.LogWarning("Login error detail: {Error}", error);
                        }
                    }

                    ErrorMessage = response?.Message ?? "Email hoặc mật khẩu không đúng";
                    return Page();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "EXCEPTION during login for email: {Email}", Input.Email);
                ErrorMessage = "Có lỗi xảy ra trong quá trình đăng nhập. Vui lòng thử lại sau.";
                return Page();
            }
            finally
            {
                _logger.LogInformation("========== END Login POST ==========");
            }
        }
    }
}