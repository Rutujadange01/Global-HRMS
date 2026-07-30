using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using System.Data;
using System.Data.SqlClient;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TECHNOSYNCERP.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static TECHNOSYNCERP.Controllers.EmployeeController;

namespace TECHNOSYNCERP.Controllers

{

    public class WebController : Controller

    {
        private readonly ILogger<WebController> _logger;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;
        public WebController(ILogger<WebController> logger, IConfiguration configuration, IWebHostEnvironment env)
        {
            _logger = logger;
            _configuration = configuration; 
            _env = env;
        }

        public async Task<IActionResult> Index()

        {
            await CleanExpiredSessions();

            if (User.Identity?.IsAuthenticated == true)
            {
                return await RedirectBasedOnRole();
            }

            return View();

        }

        public async Task<IActionResult> Nav()

        {

            return View();

        }

        public async Task<IActionResult> Modules()

        {

            return View();

        }

        public async Task<IActionResult> AboutUs()

        {

            return View();

        }

        public async Task<IActionResult> ContactUs()

        {

            return View();

        }
        public async Task<IActionResult> PrivacyPolicy()

        {

            return View();

        }
        public async Task<IActionResult> RefundPolicy()

        {

            return View();

        }
        public async Task<IActionResult> MyActivePlan()

        {

            return View();

        }
        public async Task<IActionResult> TermsandConditions()

        {

            return View();

        }

        public async Task<IActionResult> Pricing()

        {

            var plans = new List<PlanModel>();

            var connStr = _configuration.GetConnectionString("ErpConnection");

            string query = @"SELECT PlanID, PlanName, PlanType, PlanPrice, PriceText, PlanDescription, IsActive, 

                             NoOfUser, NoOfWhs, NoOfBranches, NoOfCompany 

                             FROM PlanMaster 

                             WHERE IsActive = 1 

                             ORDER BY PlanPrice ASC";

            try

            {

                await using (var con = new SqlConnection(connStr))

                {

                    await con.OpenAsync();

                    await using (var cmd = new SqlCommand(query, con))

                    {

                        await using (var rdr = await cmd.ExecuteReaderAsync())

                        {

                            while (await rdr.ReadAsync())

                            {

                                bool isActive = false;

                                var isActiveVal = rdr["IsActive"];

                                if (isActiveVal != DBNull.Value)

                                {

                                    if (isActiveVal is bool b) isActive = b;

                                    else if (isActiveVal is int i) isActive = (i == 1);

                                    else if (isActiveVal is byte by) isActive = (by == 1);

                                    else if (isActiveVal is short s) isActive = (s == 1);

                                    else if (isActiveVal is string str) isActive = (str == "1" || str.Equals("true", StringComparison.OrdinalIgnoreCase) || str.Equals("Y", StringComparison.OrdinalIgnoreCase));

                                }

                                plans.Add(new PlanModel

                                {

                                    PlanID = rdr.IsDBNull(rdr.GetOrdinal("PlanID")) ? 0 : Convert.ToInt32(rdr["PlanID"]),

                                    PlanName = rdr.IsDBNull(rdr.GetOrdinal("PlanName")) ? "" : rdr.GetString(rdr.GetOrdinal("PlanName")),

                                    PlanType = rdr.IsDBNull(rdr.GetOrdinal("PlanType")) ? "" : rdr.GetString(rdr.GetOrdinal("PlanType")),

                                    PlanPrice = rdr.IsDBNull(rdr.GetOrdinal("PlanPrice")) ? 0 : Convert.ToDecimal(rdr["PlanPrice"]),

                                    PriceText = rdr.IsDBNull(rdr.GetOrdinal("PriceText")) ? "" : rdr.GetString(rdr.GetOrdinal("PriceText")),

                                    PlanDescription = rdr.IsDBNull(rdr.GetOrdinal("PlanDescription")) ? "" : rdr.GetString(rdr.GetOrdinal("PlanDescription")),

                                    IsActive = isActive,

                                    NoOfUser = rdr.IsDBNull(rdr.GetOrdinal("NoOfUser")) ? (int?)null : Convert.ToInt32(rdr["NoOfUser"]),

                                    NoOfWhs = rdr.IsDBNull(rdr.GetOrdinal("NoOfWhs")) ? (int?)null : Convert.ToInt32(rdr["NoOfWhs"]),

                                    NoOfBranches = rdr.IsDBNull(rdr.GetOrdinal("NoOfBranches")) ? (int?)null : Convert.ToInt32(rdr["NoOfBranches"]),

                                    NoOfCompany = rdr.IsDBNull(rdr.GetOrdinal("NoOfCompany")) ? (int?)null : Convert.ToInt32(rdr["NoOfCompany"])

                                });

                            }

                        }

                    }

                }

            }

            catch (Exception ex)

            {

                ViewBag.Error = ex.Message;

            }

            return View(plans);

        }

        [HttpPost("/api/contact")]

        public async Task<IActionResult> SubmitContact([FromBody] ContactUsModel model)
        {
            try
            {
                // 1. Validate model
                if (model == null)
                {
                    return BadRequest(new { success = false, message = "Invalid request data" });
                }

                // 2. Log the received data for debugging

                // 3. Basic validation
                if (string.IsNullOrWhiteSpace(model.FullName) || string.IsNullOrWhiteSpace(model.Email))
                {
                    return BadRequest(new { success = false, message = "Name and Email are required" });
                }

                var smtpSettings = _configuration.GetSection("SmtpSettings");
                var senderEmail = smtpSettings["FromEmail"];
                var senderName = smtpSettings["SenderName"] ?? "TechnoERP Website";
                var password = smtpSettings["Password"];
                var host = smtpSettings["Server"];
                var port = int.TryParse(smtpSettings["Port"], out int p) ? p : 587;
                var enableSsl = bool.TryParse(smtpSettings["EnableSsl"], out bool s) ? s : true;
                var receiverEmail = smtpSettings["ReceiverEmail"];

                if (string.IsNullOrEmpty(senderEmail) || string.IsNullOrEmpty(password) ||
                    string.IsNullOrEmpty(host) || string.IsNullOrEmpty(receiverEmail))
                {
                    return StatusCode(500, new { success = false, message = "SMTP is not fully configured." });
                }

                // 4. Escape HTML content to prevent injection
                var safeFullName = WebUtility.HtmlEncode(model.FullName);
                var safeEmail = WebUtility.HtmlEncode(model.Email);
                var safePhone = WebUtility.HtmlEncode(model.Phone ?? "");
                var safeDepartment = WebUtility.HtmlEncode(model.Department ?? "");
                var safeMessage = WebUtility.HtmlEncode(model.Message ?? "").Replace("\n", "<br/>");

                // 5. Build email with proper formatting
                string bodyHtml = $@"
<html>
<head>
<style>
    body {{ font-family: Arial, sans-serif; background-color: #f4f4f4; margin: 0; padding: 20px; }}
    .container {{ max-width: 600px; background: #ffffff; padding: 20px; border-radius: 8px; box-shadow: 0 0 10px rgba(0,0,0,0.1); margin: auto; }}
    .header {{ background-color: #007bff; color: #ffffff; padding: 10px; border-radius: 8px 8px 0 0; text-align: center; font-size: 20px; font-weight: bold; }}
    .content {{ padding: 20px; }}
    .info-row {{ margin-bottom: 10px; line-height: 1.6; }}
    .info-row strong {{ display: inline-block; width: 120px; color: #333; }}
    .message-box {{ background-color: #f9f9f9; padding: 15px; border-left: 4px solid #007bff; margin-top: 20px; }}
    .footer {{ margin-top: 20px; text-align: center; font-size: 12px; color: #777; }}
</style>
</head>
<body>
<div class='container'>
<div class='header'>New Contact Submission</div>
<div class='content'>
<div class='info-row'><strong>Name:</strong> {safeFullName}</div>
<div class='info-row'><strong>Email:</strong> {safeEmail}</div>
<div class='info-row'><strong>Phone:</strong> {safePhone}</div>
<div class='info-row'><strong>Department:</strong> {safeDepartment}</div>
<div class='message-box'>
<strong>Message:</strong><br/><br/>
{safeMessage}
</div>
</div>
<div class='footer'>This email was generated from the TechnoERP Website contact form.</div>
</div>
</div>
</body>
</html>";

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(senderEmail, senderName),
                    Subject = $"New Contact Submission from {safeFullName} - {safeDepartment}",
                    Body = bodyHtml,
                    IsBodyHtml = true
                };

                mailMessage.To.Add(receiverEmail);

                if (!string.IsNullOrEmpty(model.Email))
                {
                    mailMessage.ReplyToList.Add(model.Email);
                }

                using (var smtpClient = new SmtpClient(host, port))
                {
                    smtpClient.Credentials = new NetworkCredential(senderEmail, password);
                    smtpClient.EnableSsl = enableSsl;
                    smtpClient.Timeout = 30000; // 30 seconds timeout

                    // 6. Try sending with detailed error logging
                    try
                    {
                        await smtpClient.SendMailAsync(mailMessage);
                        return Ok(new { success = true, message = "Email sent successfully" });
                    }
                    catch (SmtpException smtpEx)
                    {
                        return StatusCode(500, new
                        {
                            success = false,
                            message = "SMTP error occurred",
                            error = smtpEx.Message,
                            statusCode = smtpEx.StatusCode.ToString()
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error sending email",
                    error = ex.Message
                });
            }
        }

        [Authorize]
        public async Task<IActionResult> Home()
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";

            // ✅ If Admin, redirect to Dashboard controller's Dashboard action
            if (userRole == "A")
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var deviceToken = User.FindFirstValue("DeviceToken");

                // Session validation for Admin too
                if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(deviceToken))
                {
                    if (!await IsSessionActive(userId, deviceToken))
                    {
                        await HttpContext.SignOutAsync();
                        TempData["ErrorMessage"] = "Your session has expired. Please login again.";
                        return RedirectToAction("Index", "Home");
                    }
                    await UpdateSessionActivity(userId, deviceToken);
                }

                // ✅ Load menu data for Admin before redirect
                using (var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();
                    var menuAuth = GetUserAuth(userId, con);
                    HttpContext.Session.SetString("MenuAuth", JsonConvert.SerializeObject(menuAuth));
                }

                // ✅ Redirect to Dashboard Controller's Dashboard action (NOT Index)
                return RedirectToAction("Dashboard", "Dashboard");
            }

            // For non-admin users (existing code)
            if (userRole != "A")
            {
                return await UserDashboard();
            }

            var userId2 = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var deviceToken2 = User.FindFirstValue("DeviceToken");

            if (!string.IsNullOrEmpty(userId2) && !string.IsNullOrEmpty(deviceToken2))
            {
                if (!await IsSessionActive(userId2, deviceToken2))
                {
                    await HttpContext.SignOutAsync();
                    TempData["ErrorMessage"] = "Your session has expired. Please login again.";
                    return RedirectToAction("Index", "Home");
                }
                await UpdateSessionActivity(userId2, deviceToken2);
            }

            using (var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
            {
                await con.OpenAsync();
                var menuAuth = GetUserAuth(userId2, con);
                HttpContext.Session.SetString("MenuAuth", JsonConvert.SerializeObject(menuAuth));
                ViewBag.MenuAuth = menuAuth;
            }

            SetViewBagData();

            return View();
        }


        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Index");

            var user = await GetUserById(userId);
            if (user == null)
                return RedirectToAction("Index");

            ViewBag.UserPhoto = await GetUserPhotoAsync(userId);
            return View(user);
        }
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            if (model == null || string.IsNullOrEmpty(model.OldPassword) || string.IsNullOrEmpty(model.NewPassword))
                return BadRequest(new { message = "Old password and new password are required" });

            if (model.NewPassword.Length < 6)
                return BadRequest(new { message = "New password must be at least 6 characters" });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { message = "User not authenticated" });

            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
                await con.OpenAsync();

                // Verify old password
                string verifyQuery = "SELECT PasswordHash FROM Users WHERE UserID = @UserId";
                string currentHash = "";

                using (var cmd = new SqlCommand(verifyQuery, con))
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    var result = await cmd.ExecuteScalarAsync();
                    if (result != null)
                        currentHash = result.ToString();
                }

                if (currentHash != model.OldPassword)
                    return Unauthorized(new { message = "Current password is incorrect" });

                // Update password
                string updateQuery = "UPDATE Users SET PasswordHash = @NewPassword, UpdatedOn = GETDATE(), UpdatedUserID = @UserId WHERE UserID = @UserId";
                using (var cmd = new SqlCommand(updateQuery, con))
                {
                    cmd.Parameters.AddWithValue("@NewPassword", model.NewPassword);
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    await cmd.ExecuteNonQueryAsync();
                }

                // Invalidate all sessions except current one
                string invalidateQuery = @"
                    UPDATE UserSessions 
                    SET IsActive = 0, LogoutDate = GETDATE(), LogoutReason = 'Password changed'
                    WHERE UserID = @UserId AND DeviceToken != @DeviceToken AND IsActive = 1";

                using (var cmd = new SqlCommand(invalidateQuery, con))
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.Parameters.AddWithValue("@DeviceToken", User.FindFirstValue("DeviceToken") ?? "");
                    await cmd.ExecuteNonQueryAsync();
                }

                return Ok(new { message = "Password changed successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                return StatusCode(500, new { message = "An error occurred while changing password" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CheckUsername([FromBody] CheckUsernameModel model)
        {
            if (string.IsNullOrEmpty(model?.Username))
                return BadRequest(new { message = "Username is required" });

            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
                await con.OpenAsync();

                string query = "SELECT COUNT(*) FROM Users WHERE Username = @Username";
                using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Username", model.Username.Trim());

                int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                return Ok(new { exists = count > 0 });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking username");
                return StatusCode(500, new { message = "An error occurred" });
            }
        }

        [Authorize]
        // ========== MODIFY UserDashboard ACTION ==========
        [Authorize]
        public async Task<IActionResult> UserDashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var deviceToken = User.FindFirstValue("DeviceToken");

            if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(deviceToken))
            {
                if (!await IsSessionActive(userId, deviceToken))
                {
                    await HttpContext.SignOutAsync();
                    TempData["ErrorMessage"] = "Your session has expired. Please login again.";
                    return RedirectToAction("Index", "Home");
                }
                await UpdateSessionActivity(userId, deviceToken);
            }

            // ✅ Refresh menu in session and ViewBag
            using (var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
            {
                await con.OpenAsync();
                var menuAuth = GetUserAuth(userId, con);
                HttpContext.Session.SetString("MenuAuth", JsonConvert.SerializeObject(menuAuth));
                ViewBag.MenuAuth = menuAuth; // ✅ Critical for layout
            }

            SetViewBagData();
            ViewBag.UserPhoto = await GetUserPhotoAsync(userId);

            return RedirectToAction("UserDashboard", "Home");
        }


        [HttpPost]
        public async Task<IActionResult> Login([FromBody] UserLogin model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Username) || string.IsNullOrWhiteSpace(model.Password))
                return BadRequest(new { message = "Username and password are required" });

            string connectionStr = _configuration.GetConnectionString("ErpConnection");

            try
            {
                using (SqlConnection con = new SqlConnection(connectionStr))
                {
                    await con.OpenAsync();

                    // Prepare parameters for stored procedure
                    SqlParameter deviceTokenParam = new SqlParameter("@NewDeviceTokenOut", SqlDbType.NVarChar, 50)
                    {
                        Direction = ParameterDirection.Output
                    };

                    SqlParameter redirectUrlParam = new SqlParameter("@RedirectUrlOut", SqlDbType.NVarChar, 500)
                    {
                        Direction = ParameterDirection.Output
                    };

                    SqlParameter userRoleParam = new SqlParameter("@UserRoleOut", SqlDbType.Char, 1)
                    {
                        Direction = ParameterDirection.Output
                    };

                    SqlParameter userNameParam = new SqlParameter("@UserNameOut", SqlDbType.NVarChar, 200)
                    {
                        Direction = ParameterDirection.Output
                    };

                    SqlParameter companyIDParam = new SqlParameter("@CompanyIDOut", SqlDbType.NVarChar, 50)
                    {
                        Direction = ParameterDirection.Output
                    };

                    SqlParameter isAdminParam = new SqlParameter("@IsAdminOut", SqlDbType.Bit)
                    {
                        Direction = ParameterDirection.Output
                    };

                    SqlParameter hasCompanyParam = new SqlParameter("@HasCompanyOut", SqlDbType.Bit)
                    {
                        Direction = ParameterDirection.Output
                    };

                    // Initialize user and companyName variables
                    var user = new User();
                    string companyName = "";
                    string newDeviceToken = "";
                    string redirectUrl = "";
                    string userRole = "";
                    string userName = "";
                    string companyID = "";
                    bool isAdmin = false;
                    bool hasCompany = false;

                    using (SqlCommand cmd = new SqlCommand("sp_UserLogin", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Input parameters
                        cmd.Parameters.AddWithValue("@UsernameParam", model.Username.Trim());
                        cmd.Parameters.AddWithValue("@PasswordParam", model.Password.Trim());
                        cmd.Parameters.AddWithValue("@IPAddressParam", HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown");
                        cmd.Parameters.AddWithValue("@UserAgentParam", HttpContext.Request.Headers["User-Agent"].ToString());

                        // Output parameters
                        cmd.Parameters.Add(deviceTokenParam);
                        cmd.Parameters.Add(redirectUrlParam);
                        cmd.Parameters.Add(userRoleParam);
                        cmd.Parameters.Add(userNameParam);
                        cmd.Parameters.Add(companyIDParam);
                        cmd.Parameters.Add(isAdminParam);
                        cmd.Parameters.Add(hasCompanyParam);

                        // Execute and get user data
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (!await reader.ReadAsync())
                                return Unauthorized(new { message = "Invalid username or password" });

                            // Build user object from result set (same as before)
                            user.UserID = Convert.ToInt32(reader["UserID"]);
                            user.Username = reader["Username"]?.ToString() ?? "";
                            user.FullName = reader["FullName"]?.ToString() ?? "";
                            user.Email = reader["Email"]?.ToString() ?? "";
                            user.MobileNo = reader["MobileNo"]?.ToString() ?? "";
                            user.Role = reader["Role"]?.ToString() ?? "User";
                            user.IsActive = reader["IsActive"] != DBNull.Value && Convert.ToBoolean(reader["IsActive"]) ? 1 : 0;
                            user.CompanyID = reader["CompanyID"]?.ToString() ?? "";
                            user.DepartmentID = reader["DepartmentID"]?.ToString() ?? "";
                            user.Designation = reader["Designation"]?.ToString() ?? "";
                            companyName = reader["CompanyName"]?.ToString() ?? "";
                            newDeviceToken = reader["DeviceToken"]?.ToString() ?? "";

                            // Get the HasCompany flag from result set
                            hasCompany = reader["HasCompany"] != DBNull.Value && Convert.ToBoolean(reader["HasCompany"]);
                            redirectUrl = reader["RedirectUrl"]?.ToString() ?? "";
                        }

                        // Get output parameter values
                        userRole = userRoleParam.Value.ToString();
                        userName = userNameParam.Value.ToString();
                        companyID = companyIDParam.Value.ToString();
                        isAdmin = Convert.ToBoolean(isAdminParam.Value);

                        // Get device token from output parameter (if not available from result set)
                        if (string.IsNullOrEmpty(newDeviceToken))
                            newDeviceToken = deviceTokenParam.Value.ToString();

                        // Get redirect URL from output parameter (if not available from result set)
                        if (string.IsNullOrEmpty(redirectUrl))
                            redirectUrl = redirectUrlParam.Value.ToString();
                    }

                    // Get user permissions
                    var menuAuth = GetUserAuth(user.UserID.ToString(), con);

                    // STORE ONLY ESSENTIAL CLAIMS IN COOKIE (SAME AS BEFORE)
                    var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim("FullName", user.FullName ?? ""),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim(ClaimTypes.MobilePhone, user.MobileNo ?? ""),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("DeviceToken", newDeviceToken),
                new Claim("CompanyID", user.CompanyID ?? ""),
                new Claim("CompanyName", companyName),
                new Claim("DepartmentID", user.DepartmentID ?? ""),
                new Claim("Designation", user.Designation ?? "")
            };

                    // Store permissions in Session (NOT in cookie) - SAME AS BEFORE
                    HttpContext.Session.SetString("MenuAuth", JsonConvert.SerializeObject(menuAuth));
                    HttpContext.Session.SetString("UserRole", user.Role);
                    HttpContext.Session.SetString("UserFullName", user.FullName);
                    HttpContext.Session.SetString("CompanyID", user.CompanyID ?? "");
                    HttpContext.Session.SetString("CompanyName", companyName);
                    HttpContext.Session.SetString("UserId", user.UserID.ToString());

                    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var authProps = new AuthenticationProperties
                    {
                        IsPersistent = true,
                        ExpiresUtc = DateTime.UtcNow.AddDays(30),
                        AllowRefresh = true
                    };

                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(identity),
                        authProps);

                    // EXACT SAME RESPONSE STRUCTURE AS BEFORE
                    return Ok(new
                    {
                        message = "Login successful",
                        deviceToken = newDeviceToken,
                        redirectUrl = redirectUrl, // Now dynamically set based on company access
                        userRole = user.Role,
                        userName = user.FullName,
                        companyID = user.CompanyID,
                        isAdmin = user.Role == "A"
                    });
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Login SQL error");

                // Handle specific SQL errors
                if (ex.Message.Contains("Username and password are required"))
                    return BadRequest(new { message = "Username and password are required" });
                else if (ex.Message.Contains("Invalid username or password"))
                    return Unauthorized(new { message = "Invalid username or password" });
                else if (ex.Message.Contains("Your account is inactive"))
                    return Unauthorized(new { message = "Your account is inactive. Please contact administrator." });
                else
                    return StatusCode(500, new { message = "An error occurred during login" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login error");
                return StatusCode(500, new { message = "An error occurred during login" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AutoLogin([FromBody] string deviceToken)
        {
            if (string.IsNullOrEmpty(deviceToken))
                return BadRequest(new { message = "Device token missing" });

            string connectionStr = _configuration.GetConnectionString("ErpConnection");

            try
            {
                using (SqlConnection con = new SqlConnection(connectionStr))
                {
                    await con.OpenAsync();

                    string query = @"
                SELECT 
                    u.UserID, u.Username, u.FullName, u.Email, u.MobileNo,
                    u.Role, u.IsActive, u.DepartmentID, u.Designation,
                    c.CompanyName, c.CompanyID,
                    s.SessionID
                FROM Users u
                INNER JOIN UserSessions s ON u.UserID = s.UserID 
                    AND s.DeviceToken = @Token
                    AND s.IsActive = 1
                    AND s.ExpiryDate > GETDATE()
                LEFT JOIN CompanyMaster c ON u.CompanyID = c.CompanyID
                WHERE u.IsActive = 1";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@Token", deviceToken);
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (!await reader.ReadAsync())
                                return Unauthorized(new { message = "Invalid or expired token" });

                            string sessionId = reader["SessionID"].ToString();
                            string companyName = reader["CompanyName"]?.ToString() ?? "";

                            var user = new User
                            {
                                UserID = Convert.ToInt32(reader["UserID"]),
                                Username = reader["Username"]?.ToString() ?? "",
                                FullName = reader["FullName"]?.ToString() ?? "",
                                Email = reader["Email"]?.ToString() ?? "",
                                MobileNo = reader["MobileNo"]?.ToString() ?? "",
                                Role = reader["Role"]?.ToString() ?? "User",
                                CompanyID = reader["CompanyID"]?.ToString() ?? "",
                                DepartmentID = reader["DepartmentID"]?.ToString() ?? "",
                                Designation = reader["Designation"]?.ToString() ?? ""
                            };

                            reader.Close();

                            // Update last activity
                            string updateActivityQuery = @"
                        UPDATE UserSessions 
                        SET LastActivity = GETDATE()
                        WHERE SessionID = @SessionID";

                            using (SqlCommand updateCmd = new SqlCommand(updateActivityQuery, con))
                            {
                                updateCmd.Parameters.AddWithValue("@SessionID", sessionId);
                                await updateCmd.ExecuteNonQueryAsync();
                            }

                            // ✅ IMPORTANT: Get user permissions from database
                            var menuAuth = GetUserAuth(user.UserID.ToString(), con);

                            // ✅ STORE IN SESSION (MUST BE DONE BEFORE SIGNIN)
                            HttpContext.Session.SetString("MenuAuth", JsonConvert.SerializeObject(menuAuth));
                            HttpContext.Session.SetString("UserRole", user.Role);
                            HttpContext.Session.SetString("UserFullName", user.FullName);
                            HttpContext.Session.SetString("CompanyID", user.CompanyID ?? "");
                            HttpContext.Session.SetString("CompanyName", companyName);
                            HttpContext.Session.SetString("UserId", user.UserID.ToString());

                            // ✅ MINIMAL CLAIMS
                            var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                        new Claim(ClaimTypes.Name, user.Username),
                        new Claim("FullName", user.FullName),
                        new Claim(ClaimTypes.Email, user.Email ?? ""),
                        new Claim(ClaimTypes.MobilePhone, user.MobileNo ?? ""),
                        new Claim(ClaimTypes.Role, user.Role),
                        new Claim("DeviceToken", deviceToken),
                        new Claim("CompanyName", companyName),
                        new Claim("CompanyID", user.CompanyID ?? ""),
                        new Claim("DepartmentID", user.DepartmentID ?? ""),
                        new Claim("Designation", user.Designation ?? "")
                    };

                            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                            var authProps = new AuthenticationProperties
                            {
                                IsPersistent = true,
                                ExpiresUtc = DateTime.UtcNow.AddDays(30)
                            };

                            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                                new ClaimsPrincipal(identity), authProps);

                            string redirectUrl = user.Role == "A" ?
                                Url.Action("Dashboard", "Dashboard") :
                                Url.Action("UserDashboard", "Home");

                            return Ok(new
                            {
                                message = "Auto login successful",
                                redirectUrl = redirectUrl,
                                companyID = user.CompanyID,
                                isAdmin = user.Role == "A"
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during auto login");
                return StatusCode(500, new { message = "An error occurred during auto login." });
            }
        }
        [HttpPost]
        public async Task<IActionResult> KeepAlive([FromBody] string deviceToken)
        {
            if (string.IsNullOrEmpty(deviceToken))
                return BadRequest();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
                await con.OpenAsync();

                string query = @"
            UPDATE UserSessions 
            SET LastActivity = GETDATE()
            WHERE UserID = @UserId AND DeviceToken = @DeviceToken AND IsActive = 1";

                using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@DeviceToken", deviceToken);
                await cmd.ExecuteNonQueryAsync();

                return Ok();
            }
            catch
            {
                return StatusCode(500);
            }
        }
        // ========== ADD/UPDATE GetUserMenu ACTION ==========
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetUserMenu()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
                await con.OpenAsync();

                var menuAuth = GetUserAuth(userId, con);

                // Store in session
                HttpContext.Session.SetString("MenuAuth", JsonConvert.SerializeObject(menuAuth));

                return Ok(new { success = true, menuAuth = menuAuth });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user menu");
                return Ok(new { success = false, message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Username) ||
                string.IsNullOrEmpty(request.ExistingPassword) ||
                string.IsNullOrEmpty(request.NewPassword))
            {
                return BadRequest(new { message = "All fields are required" });
            }

            if (request.NewPassword.Length < 6)
                return BadRequest(new { message = "New password must be at least 6 characters" });

            string connectionStr = _configuration.GetConnectionString("ErpConnection");

            try
            {
                using (SqlConnection con = new SqlConnection(connectionStr))
                {
                    await con.OpenAsync();

                    // Verify existing password
                    string verifyQuery = @"
                        SELECT UserID, PasswordHash 
                        FROM Users 
                        WHERE Username = @Username AND IsActive = 1";

                    string userId = null;
                    string currentHash = null;

                    using (SqlCommand cmd = new SqlCommand(verifyQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Username", request.Username);
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (!await reader.ReadAsync())
                                return NotFound(new { message = "User not found" });

                            userId = reader["UserID"].ToString();
                            currentHash = reader["PasswordHash"]?.ToString();
                        }
                    }

                    if (currentHash != request.ExistingPassword)
                        return Unauthorized(new { message = "Current password is incorrect" });

                    // Update password
                    string updateQuery = "UPDATE Users SET PasswordHash = @NewPassword, UpdatedOn = GETDATE() WHERE UserID = @UserId";
                    using (SqlCommand cmd = new SqlCommand(updateQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@NewPassword", request.NewPassword);
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        await cmd.ExecuteNonQueryAsync();
                    }

                    // Invalidate all sessions for this user
                    string invalidateQuery = @"
                        UPDATE UserSessions 
                        SET IsActive = 0, LogoutDate = GETDATE(), LogoutReason = 'Password changed'
                        WHERE UserID = @UserId AND IsActive = 1";

                    using (SqlCommand cmd = new SqlCommand(invalidateQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        await cmd.ExecuteNonQueryAsync();
                    }

                    // If current user changed their own password, sign them out
                    var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (currentUserId == userId)
                    {
                        await HttpContext.SignOutAsync();
                        HttpContext.Session.Clear();
                    }

                    return Ok(new { message = "Password reset successful. Please login with your new password." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Password reset error");
                return StatusCode(500, new { message = "An error occurred while resetting password" });
            }
        }

        public async Task<IActionResult> Logout()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var deviceToken = User.FindFirstValue("DeviceToken");

            if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(deviceToken))
            {
                await InvalidateUserSession(userId, deviceToken, "User logged out");
            }

            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        // ========== PRIVATE HELPER METHODS ==========

        private void SetViewBagData()
        {
            ViewBag.UserName = HttpContext.Session.GetString("UserFullName") ??
                               User.FindFirst("FullName")?.Value ??
                               User.FindFirstValue(ClaimTypes.Name) ?? "User";
            ViewBag.Name = HttpContext.Session.GetString("Name") ??
                              User.FindFirst("Name")?.Value ??
                              User.FindFirstValue(ClaimTypes.Name) ?? "User";

            ViewBag.CompanyName = HttpContext.Session.GetString("CompanyName") ??
                                  User.FindFirst("CompanyName")?.Value ?? "Company";

            ViewBag.CompanyID = HttpContext.Session.GetString("CompanyID") ??
                                User.FindFirst("CompanyID")?.Value ?? "";

            ViewBag.UserRole = HttpContext.Session.GetString("UserRole") ??
                               User.FindFirst(ClaimTypes.Role)?.Value ?? "User";

            var menuAuthJson = HttpContext.Session.GetString("MenuAuth");
            if (!string.IsNullOrEmpty(menuAuthJson))
            {
                ViewBag.MenuAuth = JsonConvert.DeserializeObject<List<Dictionary<string, string>>>(menuAuthJson);
            }
        }

        private async Task<IActionResult> RedirectBasedOnRole()
        {
            if (User.Identity?.IsAuthenticated != true)
                return RedirectToAction("Index", "Home");

            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";

            if (userRole == "A")
            {
                return await Home();
            }
            else
            {
                return await UserDashboard();
            }
        }

        private async Task<User> GetUserById(string userId)
        {
            using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
            await con.OpenAsync();

            string query = @"
                SELECT UserID, Username, FullName, Email, MobileNo, Role, 
                       CompanyID, DepartmentID, Designation, DOB, IsActive
                FROM Users 
                WHERE UserID = @UserId";

            using var cmd = new SqlCommand(query, con);
            cmd.Parameters.AddWithValue("@UserId", userId);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new User
                {
                    UserID = Convert.ToInt32(reader["UserID"]),
                    Username = reader["Username"]?.ToString() ?? "",
                    FullName = reader["FullName"]?.ToString() ?? "",
                    Email = reader["Email"]?.ToString() ?? "",
                    MobileNo = reader["MobileNo"]?.ToString() ?? "",
                    Role = reader["Role"]?.ToString() ?? "User",
                    CompanyID = reader["CompanyID"]?.ToString() ?? "",
                    DepartmentID = reader["DepartmentID"]?.ToString() ?? "",
                    Designation = reader["Designation"]?.ToString() ?? "",
                    DOB = reader["DOB"] != DBNull.Value ? Convert.ToDateTime(reader["DOB"]) : (DateTime?)null,
                    IsActive = Convert.ToInt32(reader["IsActive"])
                };
            }

            return null;
        }

        private async Task<string> GetUserPhotoAsync(string userId)
        {
            string base64Image = "";

            if (string.IsNullOrEmpty(userId))
                return base64Image;

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
            {
                using (SqlCommand cmd = new SqlCommand("SELECT UPhoto FROM Users WHERE UserID = @UserID", con))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    await con.OpenAsync();
                    var result = await cmd.ExecuteScalarAsync();

                    if (result != null && result != DBNull.Value)
                    {
                        byte[] imageBytes = (byte[])result;
                        base64Image = Convert.ToBase64String(imageBytes);
                    }
                }
            }

            return base64Image;
        }

        private async Task<bool> IsSessionActive(string userId, string deviceToken)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(deviceToken))
                return false;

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
                _logger.LogError(ex, "Error checking session status");
                return false;
            }
        }

        private async Task UpdateSessionActivity(string userId, string deviceToken)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(deviceToken))
                return;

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
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating session activity");
            }
        }

        private async Task InvalidateUserSession(string userId, string deviceToken, string reason)
        {
            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
                await con.OpenAsync();

                string query = @"
                    UPDATE UserSessions 
                    SET IsActive = 0, 
                        LogoutDate = GETDATE(),
                        LogoutReason = @Reason
                    WHERE UserID = @UserId 
                        AND DeviceToken = @DeviceToken 
                        AND IsActive = 1";

                using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@DeviceToken", deviceToken);
                cmd.Parameters.AddWithValue("@Reason", reason);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error invalidating user session");
            }
        }

        private async Task CleanExpiredSessions()
        {
            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
                await con.OpenAsync();

                string query = @"
                    UPDATE UserSessions 
                    SET IsActive = 0, 
                        LogoutDate = GETDATE(),
                        LogoutReason = 'Session expired'
                    WHERE (ExpiryDate < GETDATE() OR LastActivity < DATEADD(HOUR, -24, GETDATE()))
                        AND IsActive = 1";

                using var cmd = new SqlCommand(query, con);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning expired sessions");
            }
        }

        private List<Dictionary<string, string>> GetUserAuth(string userId, SqlConnection con)
        {
            var result = new List<Dictionary<string, string>>();
            string query = @"
                SELECT T2.MenuName, T2.MenuID, T2.ParentID, T2.Controller, 
                       T2.Action, T2.Icon, T2.MenuOrderID,
                       T1.Username, T1.Role, COALESCE(T0.Auth, 'N') AS Auth
                FROM Menu T2
                LEFT JOIN MenuAuth T0 ON T0.MenuId = T2.MenuId AND T0.UserID = @UserID
                LEFT JOIN Users T1 ON T0.UserID = T1.UserID
                WHERE T2.IsActive='Y' and T0.Auth='Y'";

            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@UserID", userId);
                using (var rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        var dict = new Dictionary<string, string>();
                        for (int i = 0; i < rdr.FieldCount; i++)
                            dict[rdr.GetName(i)] = rdr[i]?.ToString() ?? "";
                        result.Add(dict);
                    }
                }
            }
            return result;
        }

        //Payment integration

        //Payment integration


        [HttpPost]
        public async Task<IActionResult> SendVerificationCode([FromBody] SendCodeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Email))
                return Json(new { success = false, message = "Email is required." });

            string connectionString = _configuration.GetConnectionString("ErpConnection");

            try
            {
                await using var con = new SqlConnection(connectionString);
                await con.OpenAsync();

                await using (var checkCmd = new SqlCommand("SELECT COUNT(1) FROM Users WHERE Email = @Email", con))
                {
                    checkCmd.Parameters.AddWithValue("@Email", request.Email.Trim());
                    int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());

                    if (exists == 0)
                    {
                        // Don't reveal whether the email exists or not
                        return Json(new { success = true, message = "If this email is registered, a code has been sent." });
                    }
                }

                string code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
                string codeHash = HashCode6(code);

                // FIX: use ClaimTypes.Email here so VerifyCode's FindFirstValue(ClaimTypes.Email) actually finds it
                var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Email, request.Email.Trim()),
            new Claim("codeHash", codeHash)
        };

                var jwtSecret = _configuration["JwtSettings:Secret"];
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
                var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                var token = new JwtSecurityToken(
                    issuer: "TechnoHRMS",
                    claims: claims,
                    expires: DateTime.UtcNow.AddMinutes(10),
                    signingCredentials: creds);

                string jwt = new JwtSecurityTokenHandler().WriteToken(token);

                Response.Cookies.Append("PendingVerification", jwt, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddMinutes(10)
                });

                await SendVerificationEmail(request.Email.Trim(), code);

                return Json(new { success = true, message = "Verification code sent." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending verification code");
                return Json(new { success = false, message = "Something went wrong. Please try again." });
            }
        }

        [HttpPost]
        public IActionResult VerifyCode([FromBody] VerifyCodeRequest request)
        {
            if (!Request.Cookies.TryGetValue("PendingVerification", out string jwt) || string.IsNullOrEmpty(jwt))
                return Json(new { success = false, message = "Code expired. Please request a new one." });

            if (string.IsNullOrWhiteSpace(request?.Code))
                return Json(new { success = false, message = "Please enter the code." });

            string email, storedHash;

            try
            {
                var jwtSecret = _configuration["JwtSettings:Secret"];
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));

                var principal = new JwtSecurityTokenHandler().ValidateToken(jwt, new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = "TechnoHRMS",
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    IssuerSigningKey = key
                }, out _);

                email = principal.FindFirstValue(ClaimTypes.Email);   // now matches what SendVerificationCode stores
                storedHash = principal.FindFirstValue("codeHash");
            }
            catch
            {
                return Json(new { success = false, message = "Code expired. Please request a new one." });
            }

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(storedHash))
                return Json(new { success = false, message = "Code expired. Please request a new one." });

            string submittedHash = HashCode6(request.Code.Trim());

            bool isValid = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(storedHash),
                Encoding.UTF8.GetBytes(submittedHash));

            if (!isValid)
                return Json(new { success = false, message = "Invalid code." });

            Response.Cookies.Delete("PendingVerification");

            var sessionClaims = new List<Claim> { new Claim(ClaimTypes.Email, email) };
            var jwtSecret2 = _configuration["JwtSettings:Secret"];
            var sessionKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret2));
            var sessionCreds = new SigningCredentials(sessionKey, SecurityAlgorithms.HmacSha256);

            var sessionToken = new JwtSecurityToken(
                issuer: "TechnoHRMS",
                claims: sessionClaims,
                expires: DateTime.UtcNow.AddDays(1),
                signingCredentials: sessionCreds);

            string sessionJwt = new JwtSecurityTokenHandler().WriteToken(sessionToken);

            Response.Cookies.Append("VerifiedSession", sessionJwt, new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(1)
            });

            return Json(new { success = true, message = "Verified." });
        }

        public async Task<IActionResult> GETPRICINGUSERS()
        {
            if (!Request.Cookies.TryGetValue("VerifiedSession", out string jwt) || string.IsNullOrEmpty(jwt))
                return Json(new { success = false, message = "Please verify your email first.", requireVerification = true });

            string email;
            try
            {
                var jwtSecret = _configuration["JwtSettings:Secret"];
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));

                var principal = new JwtSecurityTokenHandler().ValidateToken(jwt, new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = "TechnoHRMS",
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    IssuerSigningKey = key
                }, out _);

                email = principal.FindFirstValue(ClaimTypes.Email)?.Trim();
            }
            catch
            {
                return Json(new { success = false, message = "Session expired. Please verify again.", requireVerification = true });
            }

            if (string.IsNullOrEmpty(email))
                return Json(new { success = false, message = "Session expired. Please verify again.", requireVerification = true });

            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                // Join CompanyMaster to get the real company name, since Users has no CompanyName column
                string query = @"
            SELECT u.*, c.CompanyName AS ResolvedCompanyName
            FROM Users u
            LEFT JOIN CompanyMaster c ON u.CompanyID = c.CompanyID
            WHERE u.Email = @Email";

                await using var con = new SqlConnection(connectionString);
                await con.OpenAsync();
                await using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Email", email);
                await using var rdr = await cmd.ExecuteReaderAsync();

                if (await rdr.ReadAsync())
                {
                    var user = new Dictionary<string, object>();
                    for (int i = 0; i < rdr.FieldCount; i++)
                        user[rdr.GetName(i)] = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

                    user["success"] = true;
                    user["userId"] = user.GetValueOrDefault("UserID");
                    user["userName"] = user.GetValueOrDefault("FullName")?.ToString() ?? "Guest User";
                    user["mobile"] = user.GetValueOrDefault("MobileNo")?.ToString() ?? "";
                    user["email"] = user.GetValueOrDefault("Email")?.ToString() ?? "";
                    user["companyName"] = user.GetValueOrDefault("ResolvedCompanyName")?.ToString() ?? "";

                    return Json(user);
                }

                return Json(new { success = false, message = "User not found." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching pricing user");
                return Json(new { success = false, message = "An error occurred." });
            }
        }

        private async Task SendVerificationEmail(string toEmail, string code)
        {
            var smtpSettings = _configuration.GetSection("SmtpSettings");
            var senderEmail = smtpSettings["FromEmail"];
            var senderName = smtpSettings["SenderName"] ?? "TechnoHRMS";
            var password = smtpSettings["Password"];
            var host = smtpSettings["Server"];
            var port = int.TryParse(smtpSettings["Port"], out int p) ? p : 587;
            var enableSsl = bool.TryParse(smtpSettings["EnableSsl"], out bool s) ? s : true;

            string bodyHtml = $@"
<html>
<body style='font-family:Arial,sans-serif;background:#f4f4f4;padding:20px;'>
  <div style='max-width:480px;margin:auto;background:#fff;border-radius:8px;padding:24px;box-shadow:0 0 10px rgba(0,0,0,0.1);'>
    <h2 style='color:#f15e8c;margin-top:0;'>Your Verification Code</h2>
    <p style='color:#333;font-size:15px;'>Use the code below to verify your email and continue to checkout:</p>
    <div style='font-size:32px;font-weight:700;letter-spacing:6px;color:#1e293b;background:#f8f9fa;padding:16px;text-align:center;border-radius:8px;margin:16px 0;'>{code}</div>
    <p style='color:#777;font-size:13px;'>This code expires in 10 minutes. If you didn't request this, you can ignore this email.</p>
  </div>
</body>
</html>";

            var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = "Your TechnoHRMS verification code",
                Body = bodyHtml,
                IsBodyHtml = true
            };
            mailMessage.To.Add(toEmail);

            using var smtpClient = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(smtpSettings["Username"], password),
                EnableSsl = enableSsl,
                Timeout = 30000
            };

            await smtpClient.SendMailAsync(mailMessage);
        }

        private string HashCode6(string input)
        {
            using var sha256 = SHA256.Create();
            return Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(input)));
        }

        public class SendCodeRequest { public string Email { get; set; } }
        public class VerifyCodeRequest { public string Code { get; set; } }
        public async Task<IActionResult> RederFromApi(string? id)
        {
            await HttpContext.SignOutAsync();

            if (string.IsNullOrWhiteSpace(id))
            {
                return RedirectToAction("Login", "Home");
            }

            List<Claim> claims = new();

            string connectionStr = _configuration.GetConnectionString("ErpConnection");

            const string query = "SELECT * FROM Users WHERE UserID= @UserID";

            await using SqlConnection con = new(connectionStr);

            await con.OpenAsync();

            await using SqlCommand cmd = new(query, con);

            cmd.Parameters.AddWithValue("@UserID", id);

            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return RedirectToAction("Login", "Home");
            }

            claims.Add(new Claim(ClaimTypes.NameIdentifier, reader["UserID"]?.ToString() ?? string.Empty));

            claims.Add(new Claim(
                ClaimTypes.Name,
                $"{reader["FristName"]} {reader["LastName"]}".Trim()
            ));

            claims.Add(new Claim(
                ClaimTypes.Email,
                reader["Email"]?.ToString() ?? string.Empty
            ));

            claims.Add(new Claim(
                ClaimTypes.MobilePhone,
                reader["Mobile"]?.ToString() ?? string.Empty
            ));

            claims.Add(new Claim("UserType", reader["UserType"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("UserCount", reader["UserCount"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("CompanyName", reader["CompanyName"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("Plan", reader["Plan"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("PlanType", reader["PlanType"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("TokenExpiry", reader["TokenExpiry"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("IsActive", reader["IsActive"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("LinkedUserID", reader["LinkedUserID"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("ActiveFrom", reader["ActiveFrom"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("ActiveTo", reader["ActiveTo"]?.ToString() ?? string.Empty));
            claims.Add(new Claim("DeviceToken", reader["AuthToken"]?.ToString() ?? string.Empty));

            ClaimsIdentity identity = new(claims, "Cookies");

            AuthenticationProperties authProps = new()
            {
                IsPersistent = true,
                ExpiresUtc = DateTime.UtcNow.AddDays(15)
            };

            await HttpContext.SignInAsync(
                "Cookies",
                new ClaimsPrincipal(identity),
                authProps
            );

            return RedirectToAction("Home", "Home");
        }

        public async Task<IActionResult> GETPRICINGPLANS()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                string query = @"SELECT * FROM PricingPlans";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;

                        await using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            while (await rdr.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    string columnName = rdr.GetName(i);
                                    object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

                                    if (value is bool boolValue)
                                    {
                                        row[columnName] = boolValue ? 1 : 0;
                                    }
                                    else if (value is DateTime dateValue)
                                    {
                                        row[columnName] = dateValue.ToString("yyyy-MM-dd");
                                    }
                                    else
                                    {
                                        row[columnName] = value;
                                    }
                                }

                                dataList.Add(row);
                            }
                        }
                    }
                }

                return Json(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        public async Task<IActionResult> GETPLANDETAILS()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                string query = @"SELECT * FROM UserPlan WHERE UserID = @userId";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;

                        // Add the SQL parameter
                        cmd.Parameters.Add("@userId", SqlDbType.Int).Value = userId;

                        await using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            while (await rdr.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    string columnName = rdr.GetName(i);
                                    object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

                                    if (value is bool boolValue)
                                    {
                                        row[columnName] = boolValue ? 1 : 0;
                                    }
                                    else if (value is DateTime dateValue)
                                    {
                                        row[columnName] = dateValue.ToString("yyyy-MM-dd");
                                    }
                                    else
                                    {
                                        row[columnName] = value;
                                    }
                                }

                                dataList.Add(row);
                            }
                        }
                    }
                }

                return Json(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

    }

}

