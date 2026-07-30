using Microsoft.AspNetCore.Authentication;

using System.Data.SqlClient;

using System.Security.Claims;

namespace TECHNOSYNCERP.Middleware

{

    public class SessionValidationMiddleware

    {

        private readonly RequestDelegate _next;

        private readonly IConfiguration _configuration;

        private readonly ILogger<SessionValidationMiddleware> _logger;

        public SessionValidationMiddleware(

            RequestDelegate next,

            IConfiguration configuration,

            ILogger<SessionValidationMiddleware> logger)

        {

            _next = next;

            _configuration = configuration;

            _logger = logger;

        }

        public async Task InvokeAsync(HttpContext context)

        {

            // ✅ CRITICAL: Ensure session is loaded

            await context.Session.LoadAsync();

            var path = context.Request.Path.Value ?? "";

            var method = context.Request.Method;

            // Skip validation for ALL non-GET requests

            if (method != "GET")

            {

                await _next(context);

                return;

            }

            // Skip static files and public endpoints

            var skipPaths = new[] {

        "/css/", "/js/", "/images/", "/lib/", "/favicon.ico",

        "/Home/Login", "/Home/AutoLogin", "/Home/KeepAlive",

        "/Home/CheckSession", "/Home/CheckUsername", "/Home/ResetPassword",

        "/Employee/GetNotificationCount", "/Home/GetUserMenu"

    };

            if (skipPaths.Any(p => path.StartsWith(p)))

            {

                await _next(context);

                return;

            }

            // ✅ Check authentication properly

            if (context.User?.Identity?.IsAuthenticated == true)

            {

                var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                var deviceToken = context.User.FindFirst("DeviceToken")?.Value;

                if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(deviceToken))

                {

                    // Check session cache

                    var sessionValid = context.Session.GetString($"SessionValid_{userId}");

                    var lastCheckStr = context.Session.GetString($"SessionValidTime_{userId}");

                    bool needsValidation = true;

                    if (!string.IsNullOrEmpty(sessionValid) && !string.IsNullOrEmpty(lastCheckStr))

                    {

                        if (DateTime.TryParse(lastCheckStr, out var lastCheck))

                        {

                            if ((DateTime.UtcNow - lastCheck).TotalMinutes < 5) // Reduced for testing

                            {

                                needsValidation = false;

                            }

                        }

                    }

                    if (needsValidation)

                    {

                        var isValid = await ValidateSessionFromDb(userId, deviceToken);

                        if (!isValid)

                        {

                            await InvalidateSession(context, userId, deviceToken);

                            return;

                        }

                        // Update cache

                        context.Session.SetString($"SessionValid_{userId}", "true");

                        context.Session.SetString($"SessionValidTime_{userId}", DateTime.UtcNow.ToString());

                    }

                    // Update activity

                    await UpdateLastActivityThrottled(context, userId, deviceToken);

                }

            }

            await _next(context);

        }

        private async Task<bool> ValidateSessionFromDb(string userId, string deviceToken)

        {

            try

            {

                using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));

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

            catch (Exception ex)

            {

                _logger.LogError(ex, "Session validation error for user {UserId}", userId);

                return false;

            }

        }

        private async Task UpdateLastActivityThrottled(HttpContext context, string userId, string deviceToken)

        {

            var lastUpdate = context.Session.GetString($"LastActivity_{userId}");

            if (string.IsNullOrEmpty(lastUpdate) ||

                !DateTime.TryParse(lastUpdate, out var lastUpdateTime) ||

                (DateTime.UtcNow - lastUpdateTime).TotalMinutes >= 5) // Every 5 minutes

            {

                try

                {

                    using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));

                    await con.OpenAsync();

                    string query = @"

                        UPDATE UserSessions 

                        SET LastActivity = GETDATE()

                        WHERE UserID = @UserId 

                            AND DeviceToken = @DeviceToken 

                            AND IsActive = 1";

                    using var cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@UserId", userId);

                    cmd.Parameters.AddWithValue("@DeviceToken", deviceToken);

                    await cmd.ExecuteNonQueryAsync();

                    context.Session.SetString($"LastActivity_{userId}", DateTime.UtcNow.ToString());

                }

                catch (Exception ex)

                {

                    _logger.LogError(ex, "Error updating last activity");

                }

            }

        }

        private async Task InvalidateSession(HttpContext context, string userId, string deviceToken)

        {

            try

            {

                using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));

                await con.OpenAsync();

                string query = @"

                    UPDATE UserSessions 

                    SET IsActive = 0, 

                        LogoutDate = GETDATE(),

                        LogoutReason = 'Session expired by middleware'

                    WHERE UserID = @UserId 

                        AND DeviceToken = @DeviceToken 

                        AND IsActive = 1";

                using var cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@UserId", userId);

                cmd.Parameters.AddWithValue("@DeviceToken", deviceToken);

                await cmd.ExecuteNonQueryAsync();

            }

            catch (Exception ex)

            {

                _logger.LogError(ex, "Error invalidating session");

            }

            context.Session.Clear();

            await context.SignOutAsync();

            context.Response.Redirect("/Home/Index?sessionExpired=true");

        }

    }

    public static class SessionValidationMiddlewareExtensions

    {

        public static IApplicationBuilder UseSessionValidationMiddleware(this IApplicationBuilder builder)

        {

            return builder.UseMiddleware<SessionValidationMiddleware>();

        }

    }

}
