using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AutoMapper;
using api.Data;
using System.Text;
using api.Helpers;
using api.Helpers.MiddleWare;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using api.Interfaces;
using api.Services;
using api.Services.Frontend;
using System.Security.Claims;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers(options =>
{
    options.Filters.Add<FormatResponseFilter>();
});

// Add Razor Pages cho Frontend
builder.Services.AddRazorPages(options =>
    {
        options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
        options.Conventions.AddPageRoute("/Admin/Index", "/admin/dashboard");
    })
    .AddViewOptions(options =>
    {
        options.HtmlHelperOptions.ClientValidationEnabled = false;
    });

builder.Services.AddEndpointsApiExplorer();

// Cấu hình Swagger
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SmartJob", Version = "v1" });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);

    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Nhập JWT token vào đây (Bearer {token})"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

// Database Context
builder.Services.AddDbContext<ApplicationDBContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// Đăng ký ASP.NET Core Identity
builder.Services.AddIdentity<api.Models.User, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDBContext>()
.AddDefaultTokenProviders();

// JWT Configuration
var jwtSettings = builder.Configuration.GetSection("JWT");
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

// HttpContext Accessor
builder.Services.AddHttpContextAccessor();

// THÊM DATA PROTECTION CHO CẢ DEV VÀ PRODUCTION
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(Directory.GetCurrentDirectory(), "Keys")))
    .SetApplicationName("SmartJob")
    .SetDefaultKeyLifetime(TimeSpan.FromDays(90));

// Authentication - Tách biệt Cookie và JWT
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    // Cookie cho Razor Pages
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.Name = ".SmartJob.Auth";
        options.Cookie.IsEssential = true;
        options.Cookie.Path = "/";
        options.SlidingExpiration = true;

        options.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = context =>
            {
                if (context.Request.Path.StartsWithSegments("/api/"))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";
                    return context.Response.WriteAsJsonAsync(new { message = "Unauthorized - please provide JWT token" });
                }

                if (context.Request.Path.StartsWithSegments("/Account/Login"))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";
                    return context.Response.WriteAsJsonAsync(new { message = "Unauthorized" });
                }

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            },

            OnRedirectToAccessDenied = context =>
            {
                if (context.Request.Path.StartsWithSegments("/Admin") || context.Request.Path.StartsWithSegments("/admin"))
                {
                    var returnUrl = Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
                    context.Response.Redirect($"/Account/Login?returnUrl={returnUrl}");
                    return Task.CompletedTask;
                }

                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsJsonAsync(new { message = "Access denied" });
            },

            OnValidatePrincipal = async context =>
            {
                // Kiểm tra và refresh token nếu cần
                if (context.Principal?.Identity?.IsAuthenticated == true)
                {
                    var tokenExp = context.Properties.ExpiresUtc;
                    if (tokenExp.HasValue && tokenExp.Value < DateTimeOffset.UtcNow.AddMinutes(5))
                    {
                        context.ShouldRenew = true;
                    }
                }
            },

            // THÊM EVENTS ĐỂ DEBUG
            OnSigningIn = context =>
            {
                Console.WriteLine($"Signing in: {context.Principal?.Identity?.Name}");
                return Task.CompletedTask;
            },
            OnSignedIn = context =>
            {
                Console.WriteLine($"Signed in: {context.Principal?.Identity?.Name}");
                return Task.CompletedTask;
            }
        };
    })

    // JWT cho API
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SigningKey"]!)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // Thử lấy token từ Authorization header trước
                var token = context.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();

                // Nếu không có, thử lấy từ cookie
                if (string.IsNullOrEmpty(token))
                {
                    token = context.Request.Cookies["AccessToken"];
                }

                // Nếu vẫn không có, thử lấy từ User claims (nếu đã authenticated)
                if (string.IsNullOrEmpty(token) && context.HttpContext.User.Identity?.IsAuthenticated == true)
                {
                    token = context.HttpContext.User.FindFirst("AccessToken")?.Value;
                }

                if (!string.IsNullOrEmpty(token))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            },

            OnChallenge = context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsJsonAsync(new
                {
                    status = 401,
                    message = "Unauthorized",
                    detail = "Valid JWT token is required (Bearer token)"
                });
            },

            OnForbidden = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsJsonAsync(new
                {
                    status = 403,
                    message = "Forbidden",
                    detail = "Insufficient permissions (e.g. missing required role)"
                });
            },

            OnTokenValidated = context =>
            {
                // Log token validation success
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                logger.LogDebug("Token validated for user: {UserName}", context.Principal?.Identity?.Name);
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
    {
        policy.AddAuthenticationSchemes(CookieAuthenticationDefaults.AuthenticationScheme);
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Admin");
    });
});

// AutoMapper
builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

// Đăng ký DI cho Services (Backend)
builder.Services.AddScoped<IAccountService, api.Services.AccountService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ICvService, api.Services.CvService>();
builder.Services.AddScoped<IJobService, api.Services.JobService>();
builder.Services.AddScoped<ICandidateProfileService, CandidateProfileService>();
builder.Services.AddScoped<IEmployerService, api.Services.EmployerService>();
builder.Services.AddScoped<IAdminService, api.Services.AdminService>();
builder.Services.AddScoped<api.Services.NotificationService>();
// Filters
builder.Services.AddScoped<FormatResponseFilter>();

// HttpClient cho Frontend
builder.Services.AddHttpClient("ApiClient", client =>
{
    client.BaseAddress = new Uri("https://localhost:5001/");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    UseCookies = true,
    CookieContainer = new System.Net.CookieContainer(),
    AllowAutoRedirect = false // Tự xử lý redirect
});

// Đăng ký Services cho Frontend
builder.Services.AddScoped<api.Services.Frontend.AccountService>();
builder.Services.AddScoped<api.Services.Frontend.JobService>();
builder.Services.AddScoped<api.Services.Frontend.CvService>();
builder.Services.AddScoped<api.Services.Frontend.AdminFrontendService>();
builder.Services.AddScoped<api.Services.Frontend.EmployerService>();
builder.Services.AddScoped<api.Services.Frontend.CandidateService>();
builder.Services.AddScoped<api.Services.Frontend.NotificationService>();
// Cookie Policy
builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.CheckConsentNeeded = context => false;
    options.MinimumSameSitePolicy = SameSiteMode.Lax;
});

// Cấu hình Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.Name = ".SmartJob.Session";
});

var app = builder.Build();

// Tạo thư mục Keys nếu chưa có
var keysPath = Path.Combine(Directory.GetCurrentDirectory(), "Keys");
if (!Directory.Exists(keysPath))
{
    Directory.CreateDirectory(keysPath);
}

// Seed roles & admin user
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<api.Models.User>>();

    string[] roleNames = { "Admin", "Employer", "Candidate" };

    foreach (var roleName in roleNames)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    const string adminEmail = "admin@smartjob.com";
    const string adminPassword = "admin123@";
    const string legacyAdminEmail = "admin@aibe.com";

    var adminUser = await userManager.FindByEmailAsync(adminEmail)
                   ?? await userManager.FindByEmailAsync(legacyAdminEmail);

    if (adminUser == null)
    {
        adminUser = new api.Models.User
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "Administrator",
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        await userManager.CreateAsync(adminUser, adminPassword);
    }
    else
    {
        adminUser.UserName = adminEmail;
        adminUser.Email = adminEmail;
        adminUser.NormalizedUserName = adminEmail.ToUpperInvariant();
        adminUser.NormalizedEmail = adminEmail.ToUpperInvariant();
        adminUser.EmailConfirmed = true;
        adminUser.UpdatedAt = DateTime.UtcNow;

        await userManager.UpdateAsync(adminUser);

        var removePasswordResult = await userManager.RemovePasswordAsync(adminUser);
        if (!removePasswordResult.Succeeded &&
            removePasswordResult.Errors.All(e => e.Code != "PasswordMismatch"))
        {
            var resetToken = await userManager.GeneratePasswordResetTokenAsync(adminUser);
            await userManager.ResetPasswordAsync(adminUser, resetToken, adminPassword);
        }
        else
        {
            await userManager.AddPasswordAsync(adminUser, adminPassword);
        }
    }

    if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
    {
        await userManager.AddToRoleAsync(adminUser, "Admin");
    }
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCookiePolicy();

app.UseMiddleware<GlobalException>();

app.UseRouting();



app.UseAuthentication();
app.UseAuthorization();
app.UseSession();
// FIX: Gán User từ cookie nếu chưa được gán
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated != true)
    {
        var authResult = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (authResult.Succeeded)
        {
            context.User = authResult.Principal;
            Console.WriteLine($"Fixed: Manually set User to {context.User.Identity?.Name}");
        }
    }
    await next();
});

// Middleware debug (chỉ dev) - ĐẶT SAU Authentication
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        Console.WriteLine($"=== AUTH DEBUG ===");
        Console.WriteLine($"Path: {context.Request.Path}");
        Console.WriteLine($"Method: {context.Request.Method}");

        // Kiểm tra authentication
        var authResult = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Console.WriteLine($"Cookie Auth Result: Succeeded={authResult.Succeeded}");
        if (authResult.Succeeded)
        {
            Console.WriteLine($"  Principal: {authResult.Principal?.Identity?.Name}");
        }

        Console.WriteLine($"User.Identity.IsAuthenticated: {context.User.Identity?.IsAuthenticated}");
        Console.WriteLine($"User Name: {context.User.Identity?.Name}");

        if (context.User.Identity?.IsAuthenticated == true)
        {
            Console.WriteLine("All claims:");
            foreach (var claim in context.User.Claims)
            {
                Console.WriteLine($"  {claim.Type}: {claim.Value}");
            }
        }
        else
        {
            Console.WriteLine("User is NOT authenticated");

            // Thử giải mã cookie thủ công để debug
            var cookieValue = context.Request.Cookies[".SmartJob.Auth"];
            if (!string.IsNullOrEmpty(cookieValue))
            {
                Console.WriteLine($"Auth cookie exists but not authenticated. Cookie length: {cookieValue.Length}");
                Console.WriteLine($"Cookie preview: {cookieValue.Substring(0, Math.Min(50, cookieValue.Length))}...");
            }
        }

        Console.WriteLine($"=== END AUTH DEBUG ===\n");

        await next();
    });
}

app.MapRazorPages();
app.MapControllers();

// Debug endpoints
app.MapGet("/debug-auth", async (HttpContext context) =>
{
    var user = context.User;
    var authResult = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    
    return new
    {
        // HttpContext.User
        IsAuthenticated = user.Identity?.IsAuthenticated,
        UserName = user.Identity?.Name,
        UserClaims = user.Claims.Select(c => $"{c.Type}={c.Value}").ToList(),
        
        // Authenticate Result
        AuthSucceeded = authResult.Succeeded,
        AuthPrincipalName = authResult.Principal?.Identity?.Name,
        
        // Cookies
        HasAuthCookie = context.Request.Cookies.ContainsKey(".SmartJob.Auth"),
        HasAccessToken = context.Request.Cookies.ContainsKey("AccessToken"),
        
        // Headers
        Authorization = context.Request.Headers["Authorization"].FirstOrDefault()
    };
});

app.MapGet("/test-candidate", [Authorize(Roles = "Candidate")] (HttpContext context) =>
{
    return "You are a Candidate!";
});
app.MapGet("/test-auth-only", [Authorize] (HttpContext context) =>
{
    return new
    {
        Message = "You are authenticated!",
        User = context.User.Identity?.Name
    };
});
app.Run();
