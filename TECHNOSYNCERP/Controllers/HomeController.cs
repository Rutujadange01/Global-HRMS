using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Data;
using System.Data.SqlClient;
using System.Security.Claims;
using TECHNOSYNCERP.Models;

namespace TECHNOSYNCERP.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IConfiguration _configuration;

        public HomeController(ILogger<HomeController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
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
        [Authorize]
        public IActionResult Users()
        {
            return View();
        }
        public IActionResult Register()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Invalid model data" });
            }

            try
            {
                var connStr = _configuration.GetConnectionString("ErpConnection");
                await using (var con = new SqlConnection(connStr))
                {
                    // Check if username already exists
                    // Check if Username or UserCode already exists
                    string checkQuery = @"SELECT
                        ISNULL(SUM(CASE WHEN Username = @Username THEN 1 ELSE 0 END),0) AS UsernameExists,
                        ISNULL(SUM(CASE WHEN UserCode = @UserCode THEN 1 ELSE 0 END),0) AS UserCodeExists
                    FROM Users
                    WHERE Username = @Username
                       OR UserCode = @UserCode;";

                    using (var checkCmd = new SqlCommand(checkQuery, con))
                    {
                        checkCmd.Parameters.AddWithValue("@Username", model.Username);
                        checkCmd.Parameters.AddWithValue("@UserCode", model.UserCode);

                        await con.OpenAsync();

                        using (var reader = await checkCmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool usernameExists = Convert.ToInt32(reader["UsernameExists"]) > 0;
                                bool userCodeExists = Convert.ToInt32(reader["UserCodeExists"]) > 0;

                                if (usernameExists)
                                {
                                    return Json(new
                                    {
                                        success = false,
                                        message = "Username already exists. Please choose another."
                                    });
                                }

                                if (userCodeExists)
                                {
                                    return Json(new
                                    {
                                        success = false,
                                        message = "User code already exists. Please choose another."
                                    });
                                }
                            }
                        }
                    }

                    string insertQuery = @"
                INSERT INTO Users (
                    Username, PasswordHash, FullName, Email, MobileNo,UserCode, 
                    Role, IsActive, CreatedOn
                ) VALUES (
                    @Username, @PasswordHash, @FullName, @Email, @MobileNo,@UserCode,
                    'A', '1', GETDATE()
                )";

                    await using (var cmd = new SqlCommand(insertQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Username", model.Username);
                        cmd.Parameters.AddWithValue("@PasswordHash", model.PasswordHash); // Should be hashed!
                        cmd.Parameters.AddWithValue("@FullName", model.FullName);
                        cmd.Parameters.AddWithValue("@Email", model.Email);
                        cmd.Parameters.AddWithValue("@MobileNo", model.MobileNo);
                        cmd.Parameters.AddWithValue("@UserCode", model.UserCode);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "Registration successful" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Registration Error");
                return Json(new { success = false, message = "An error occurred during registration: " + ex.Message });
            }
        }
        // ========== MODIFY Home ACTION ==========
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
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileModel model)
        {
            if (model == null)
                return BadRequest(new { message = "Invalid data" });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { message = "User not authenticated" });

            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
                await con.OpenAsync();

                string query = @"
                    UPDATE Users 
                    SET FullName = @FullName, 
                        Email = @Email, 
                        MobileNo = @MobileNo,
                        DepartmentID = @Department,
                        Designation = @Designation,
                        DOB = @DOB,
                        UpdatedOn = GETDATE(),
                        UpdatedUserID = @UserId
                    WHERE UserID = @UserId";

                using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@FullName", model.FullName ?? "");
                cmd.Parameters.AddWithValue("@Email", model.Email ?? "");
                cmd.Parameters.AddWithValue("@MobileNo", model.MobileNo ?? "");
                cmd.Parameters.AddWithValue("@Department", model.Department ?? "");
                cmd.Parameters.AddWithValue("@Designation", model.Designation ?? "");
                cmd.Parameters.AddWithValue("@DOB", model.DOB.HasValue ? (object)model.DOB.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@UserId", userId);

                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    // Update session data
                    HttpContext.Session.SetString("UserFullName", model.FullName ?? "");

                    // Update claim
                    var identity = User.Identity as ClaimsIdentity;
                    if (identity != null)
                    {
                        var oldClaim = identity.FindFirst("FullName");
                        if (oldClaim != null)
                            identity.RemoveClaim(oldClaim);
                        identity.AddClaim(new Claim("FullName", model.FullName ?? ""));
                        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
                    }

                    return Ok(new { message = "Profile updated successfully" });
                }

                return BadRequest(new { message = "Failed to update profile" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile");
                return StatusCode(500, new { message = "An error occurred while updating profile" });
            }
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

            return View("UserDashboard");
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



    }
}