// Add this using statement at the top
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authentication;

using Microsoft.AspNetCore.Authentication.Cookies;

using Microsoft.AspNetCore.DataProtection;

using Microsoft.AspNetCore.Http;

using Microsoft.AspNetCore.StaticFiles;

using Microsoft.Extensions.Caching.Memory;

using System.Data.SqlClient;

using TECHNOSYNCERP.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services

builder.Services.AddControllersWithViews();

builder.Services.AddHttpClient();

// ✅ Add Memory Cache for distributed session

builder.Services.AddMemoryCache();

builder.Services.AddDistributedMemoryCache(); // For session storage in memory

// Session configuration - fixed for IIS

builder.Services.AddSession(options =>

{

    options.IdleTimeout = TimeSpan.FromMinutes(60); // Reduced from 30 days for security

    options.Cookie.HttpOnly = true;

    options.Cookie.IsEssential = true;

    options.Cookie.SameSite = SameSiteMode.Lax;

    options.Cookie.SecurePolicy = CookieSecurePolicy.None; // Force None for HTTP testing

    options.Cookie.MaxAge = TimeSpan.FromDays(30);

    options.Cookie.Name = "TechnoSession";

});

// Data Protection with fixed key storage for IIS

builder.Services.AddDataProtection()

    .SetApplicationName("TECHNOSYNCERP")

    .SetDefaultKeyLifetime(TimeSpan.FromDays(90))

    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ASP.NET", "DataProtection-Keys")))

    .ProtectKeysWithDpapi(); // Use DPAPI for IIS

// ✅ Authentication with fixed cookie settings for IIS

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)

    .AddCookie(options =>

    {

        options.LoginPath = "/Home/Index";

        options.LogoutPath = "/Home/Logout";

        options.AccessDeniedPath = "/Home/AccessDenied";

        options.ExpireTimeSpan = TimeSpan.FromDays(30);

        options.SlidingExpiration = true;

        options.Cookie.Name = "TechnoAuth";

        options.Cookie.HttpOnly = true;

        options.Cookie.SameSite = SameSiteMode.Lax;

        options.Cookie.SecurePolicy = CookieSecurePolicy.None; // Allow HTTP

        options.Cookie.MaxAge = TimeSpan.FromDays(30);

        options.Cookie.Path = "/";

        options.Cookie.Domain = null; // Use current domain

        // ✅ Important: Add cookie manager

        options.CookieManager = new ChunkingCookieManager();

        // ✅ Add events for debugging

        options.Events = new CookieAuthenticationEvents

        {

            OnRedirectToLogin = context =>

            {

                // Handle AJAX requests

                if (context.Request.Headers["X-Requested-With"] == "XMLHttpRequest")

                {

                    context.Response.StatusCode = 401;

                    return Task.CompletedTask;

                }

                if (context.Request.Method == "POST")

                {

                    context.Response.StatusCode = 401;

                    return Task.CompletedTask;

                }

                context.Response.Redirect(context.RedirectUri);

                return Task.CompletedTask;

            },

            OnValidatePrincipal = async context =>

            {

                // Skip validation for API calls

                if (context.Request.Method == "POST" ||

                    context.Request.Method == "PUT" ||

                    context.Request.Method == "DELETE")

                {

                    return;

                }

                if (context.Request.Headers["X-Requested-With"] == "XMLHttpRequest")

                {

                    return;

                }

                var userId = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                var deviceToken = context.Principal?.FindFirst("DeviceToken")?.Value;

                if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(deviceToken))

                {

                    context.RejectPrincipal();

                    return;

                }

                var lastValidation = context.Properties.Items.ContainsKey("LastValidation")

                    ? DateTime.Parse(context.Properties.Items["LastValidation"])

                    : DateTime.MinValue;

                if ((DateTime.UtcNow - lastValidation).TotalMinutes < 30)

                {

                    return;

                }

                var configuration = context.HttpContext.RequestServices.GetService<IConfiguration>();

                var isValid = await ValidateSessionAsync(userId, deviceToken, configuration);

                if (!isValid)

                {

                    context.RejectPrincipal();

                    await context.HttpContext.SignOutAsync();

                }

                else

                {

                    context.Properties.Items["LastValidation"] = DateTime.UtcNow.ToString();

                    context.ShouldRenew = true;

                }

            },

            OnSigningIn = context =>

            {

                // Debug: Log when signing in

                var logger = context.HttpContext.RequestServices.GetService<ILogger<Program>>();

                logger?.LogInformation("User signing in: {User}", context.Principal?.Identity?.Name);

                return Task.CompletedTask;

            },

            OnSignedIn = context =>

            {

                // Debug: Log when signed in

                var logger = context.HttpContext.RequestServices.GetService<ILogger<Program>>();

                logger?.LogInformation("User signed in: {User}", context.Principal?.Identity?.Name);

                return Task.CompletedTask;

            }

        };

    });

var app = builder.Build();

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// Configure pipeline

if (!app.Environment.IsDevelopment())

{

    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();

}

// ✅ DON'T force HTTPS redirect - use it conditionally

if (app.Environment.IsDevelopment())

{

    // Development - use HTTP

}

else

{

    // Production with HTTPS

    app.UseHttpsRedirection();

}

// Static files

app.UseStaticFiles(new StaticFileOptions

{

    ContentTypeProvider = new FileExtensionContentTypeProvider

    {

        Mappings = {

            { ".shard1", "application/octet-stream" },

            { ".shard2", "application/octet-stream" }

        }

    }

});

app.UseRouting();

// ✅ IMPORTANT: Session must come before Authentication

app.UseSession();

// ✅ Authentication and Authorization

app.UseAuthentication();

app.UseAuthorization();

// Custom session validation

app.UseSessionValidationMiddleware();

// ✅ Default route

app.MapControllerRoute(

    name: "default",

    pattern: "{controller=Web}/{action=Index}/{id?}");

app.Run();

// Helper function (keep as is)

static async Task<bool> ValidateSessionAsync(string userId, string deviceToken, IConfiguration configuration)

{

    if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(deviceToken))

        return false;

    try

    {

        using var con = new SqlConnection(configuration.GetConnectionString("ErpConnection"));

        await con.OpenAsync();

        string query = @"

            SELECT COUNT(*) 

            FROM UserSessions 

            WHERE UserID = @UserId 

                AND DeviceToken = @DeviceToken 

                AND IsActive = 1 

                AND ExpiryDate > GETDATE()";

        using var cmd = new SqlCommand(query, con);

        cmd.Parameters.AddWithValue("@UserId", userId);

        cmd.Parameters.AddWithValue("@DeviceToken", deviceToken);

        int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());

        return count > 0;

    }

    catch

    {

        return false;

    }

}
