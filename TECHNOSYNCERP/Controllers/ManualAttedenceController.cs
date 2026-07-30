using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;
using System.Security.Claims;
using static TECHNOSYNCERP.Controllers.EmployeeController;
namespace TECHNOSYNCERP.Controllers
{
    [Authorize]
    public class ManualAttendanceController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;
        private readonly ILogger<ManualAttendanceController> _logger;

        public ManualAttendanceController(IConfiguration configuration, ILogger<ManualAttendanceController> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _connectionString = _configuration.GetConnectionString("ErpConnection") ??
                               _configuration.GetConnectionString("DefaultConnection");
        }

        public IActionResult ManualAttendance()
        {
            try
            {
                // ✅ CORRECT WAY TO GET CLAIMS
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userName = User.FindFirstValue(ClaimTypes.Name);
                var companyID = User.FindFirstValue("CompanyID");
                var companyName = User.FindFirstValue("CompanyName");
                var fullName = User.FindFirstValue("FullName");
                var deviceToken = User.FindFirstValue("DeviceToken");

                if (string.IsNullOrEmpty(userId))
                    return RedirectToAction("Login", "Account");

                // ✅ PASS THE CLAIMS TO THE METHOD
                var attendanceStatus = GetTodayAttendanceStatus(userId, companyID);
                var isGeofenceRequired = GetGeofenceRequired(userId, companyID);
                ViewBag.UserID = userId;
                ViewBag.Username = !string.IsNullOrEmpty(fullName) ? fullName : userName;
                ViewBag.CompanyID = companyID;
                ViewBag.CompanyName = companyName;
                ViewBag.FullName = fullName;
                ViewBag.CurrentTime = DateTime.Now.ToString("hh:mm tt");
                ViewBag.CurrentDate = DateTime.Now.ToString("dddd, MMMM dd, yyyy");
                ViewBag.TodayAttendance = attendanceStatus;
                ViewBag.IsGeofenceRequired = isGeofenceRequired;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error loading attendance: {ex.Message}");
                TempData["ErrorMessage"] = "Error loading attendance system";
                return RedirectToAction("Index", "Home");
            }
        }

        public async Task<IActionResult> ViewEmployees()
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string companyId = User.FindFirstValue("CompanyID");
                ViewBag.companyId = companyId;

                await con.OpenAsync();  // ← Now has an await

                
                return View();
            }
        }

        public IActionResult History()
        {
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> GETCOMPANYData()
        {
            var companyID = User.FindFirstValue("CompanyID");

            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                var result = new Dictionary<string, object>();

                using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    // ========== 1. COMPANY DATA with Geofencing ==========
                    string companyQuery = @"SELECT 
                        CompanyID,
                        Location,
                        Latitude AS CompanyLatitude,
                        Longitude AS CompanyLongitude,
                        GeoFenceRadius,
                        GeoFenceRequired
                    FROM CompanyMaster
                    WHERE CompanyID = @CompanyID";

                    using (var cmd = new SqlCommand(companyQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@CompanyID", companyID);
                        using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            if (await rdr.ReadAsync())
                            {
                                var companyData = new Dictionary<string, object>();
                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);
                                    if (value is bool b)
                                        companyData[rdr.GetName(i)] = b ? 1 : 0;
                                    else
                                        companyData[rdr.GetName(i)] = value;
                                }
                                result["CompanyData"] = companyData;
                            }
                            else
                            {
                                result["CompanyData"] = null;
                            }
                        }
                    }

                    // ========== 2. BRANCHES DATA with Geofencing ==========
                    string branchQuery = @"SELECT 
                        BranchID,
                        CompanyID,
                        BranchName,
                        BranchCode,
                        Description,
                        IsActive,
                        Latitude AS BranchLatitude,
                        Longitude AS BranchLongitude,
                        GeoFenceRequired AS BranchGeoFenceRequired,
                        CreatedByUName,
                        UpdatedByUName
                    FROM Master_BranchMaster
                    WHERE CompanyID = @CompanyID and GeoFenceRequired='1'
                    ORDER BY BranchID DESC";

                    var branchesList = new List<object>();

                    using (var cmd = new SqlCommand(branchQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@CompanyID", companyID);
                        using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            while (await rdr.ReadAsync())
                            {
                                var branchData = new Dictionary<string, object>();
                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);
                                    if (value is bool b)
                                        branchData[rdr.GetName(i)] = b ? 1 : 0;
                                    else
                                        branchData[rdr.GetName(i)] = value;
                                }
                                branchesList.Add(branchData);
                            }
                        }
                    }

                    result["BranchesData"] = branchesList;
                }

                return Json(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
        [HttpPost]
        public JsonResult GetAttendanceHistory(string fromDate)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                List<object> history = new List<object>();

                int companyId = int.Parse(User.FindFirstValue("CompanyID"));
                int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

                using (SqlConnection connection = new SqlConnection(connectionString))
                using (SqlCommand command = new SqlCommand("SP_GetDailyAttendanceSummary", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                    command.Parameters.Add("@CompanyID", SqlDbType.Int).Value = companyId;

                    // ✅ STRING date passed to SQL
                    command.Parameters.Add("@AttDate", SqlDbType.VarChar, 10)
                           .Value = fromDate;   // yyyy-MM-dd

                    connection.Open();

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var record = new Dictionary<string, object>();

                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                record[reader.GetName(i)] =
                                    reader.IsDBNull(i) ? null : reader.GetValue(i);
                            }

                            history.Add(record);
                        }
                    }
                }

                return Json(new { success = true, data = history });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        [HttpGet]
        private async Task<List<Dictionary<string, object>>> ExecuteReaderAsync(string query, Dictionary<string, object> parameters = null)
        {
            var result = new List<Dictionary<string, object>>();

            await using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
            await using var cmd = new SqlCommand(query, con);
            cmd.CommandTimeout = 300;

            if (parameters != null)
            {
                foreach (var param in parameters)
                {
                    cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                }
            }

            await con.OpenAsync();
            await using var rdr = await cmd.ExecuteReaderAsync();

            while (await rdr.ReadAsync())
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < rdr.FieldCount; i++)
                {
                    string colName = rdr.GetName(i);
                    object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

                    // Format data types for JavaScript
                    if (value is DateTime dateTime)
                    {
                        row[colName] = dateTime.TimeOfDay == TimeSpan.Zero
                            ? dateTime.ToString("yyyy-MM-dd")
                            : dateTime.ToString("yyyy-MM-dd HH:mm:ss");
                    }
                    else if (value is bool boolValue)
                    {
                        row[colName] = boolValue ? 1 : 0;
                    }
                    else if (value is TimeSpan timeSpan)
                    {
                        row[colName] = timeSpan.ToString(@"hh\:mm");
                    }
                    else if (value is byte[] bytes && (colName == "Image" || colName == "UserImage"))
                    {
                        row[colName] = Convert.ToBase64String(bytes);
                    }
                    else
                    {
                        row[colName] = value;
                    }
                }
                result.Add(row);
            }
            return result;
        }
        public async Task<JsonResult> GetDashboardData()

        {

            int companyId = int.Parse(User.FindFirstValue("CompanyID"));

            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try

            {

                using (var connection = new SqlConnection(_connectionString))

                {

                    await connection.OpenAsync();

                    var parameters = new DynamicParameters();

                    parameters.Add("@UserID", userId, DbType.Int32);

                    parameters.Add("@CompanyID", companyId, DbType.Int32);

                    parameters.Add("@PeriodType", DateTime.Today, DbType.Date);

                    var result = await connection.QueryFirstOrDefaultAsync(

                        "SP_GetDashboardData",

                        parameters,

                        commandType: CommandType.StoredProcedure

                    );

                    if (result == null)

                    {

                        return Json(new { success = false, message = "No data found for user" });

                    }

                    return Json(new { success = true, data = result });

                }

            }

            catch (Exception ex)

            {

                return Json(new { success = false, message = ex.Message });

            }

        }

        public async Task<IActionResult> GetMissPunchData()
        {
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @"SELECT 
                            I.UserID,
                            I.PostingDate,
                            I.Time AS InTime,
                            'Punch Out Missing, Contact with admin or add Miss Punch Request' AS StatusMessage
                        FROM ManualAttendancePunch I
                        WHERE 
                            I.UserID = @userId
                            AND I.Type = 'I'
                            AND CAST(I.PostingDate AS DATE) < CAST(GETDATE() AS DATE)
                            AND NOT EXISTS (
                                SELECT 1 
                                FROM ManualAttendancePunch O
                                WHERE 
                                    O.UserID = I.UserID
                                    AND O.Type = 'O'
                                    AND CAST(O.PostingDate AS DATE) = CAST(I.PostingDate AS DATE)
                            )
                        ORDER BY I.PostingDate;";

                var parameters = new Dictionary<string, object>
                    {
                        { "@userId", userId }
                    };

                var data = await ExecuteReaderAsync(query, parameters);

                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        // ✅ MODIFIED: Accept companyID as parameter
        private TodayAttendance GetTodayAttendanceStatus(string userId, string companyIdClaim)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    int companyId = !string.IsNullOrEmpty(companyIdClaim) ? Convert.ToInt32(companyIdClaim) : 1;

                    string query = @"SELECT TOP 1  [Time],  [Type],
                                     CASE  WHEN [Type] = 'I' THEN 'Checked In'
                                     WHEN [Type] = 'O' THEN 'Checked Out'ELSE 'No Record'
                                     END AS Status
                                    FROM ManualAttendancePunch
                                    WHERE UserID = @UserID AND CompanyID =@CompanyID
                                    AND PostingDate >= CAST(GETDATE() AS DATE)
                                    AND PostingDate < DATEADD(DAY, 1, CAST(GETDATE() AS DATE))
                                    ORDER BY PostingDate DESC, [Time] DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = Convert.ToInt32(userId);
                        cmd.Parameters.Add("@CompanyID", SqlDbType.Int).Value = companyId;

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new TodayAttendance
                                {
                                    PunchTime = reader["Time"] != DBNull.Value
                                                ? reader["Time"].ToString()
                                                : null,
                                    PunchType = reader["Type"]?.ToString()
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetTodayAttendanceStatus Error");
            }

            // Default: no punch today
            return new TodayAttendance
            {
                PunchTime = null,
                PunchType = null
            };
        }
        private int GetGeofenceRequired(string userId, string companyIdClaim)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    int companyId = !string.IsNullOrEmpty(companyIdClaim)
                                   ? Convert.ToInt32(companyIdClaim)
                                   : 1;

                    string query = @"
                SELECT TOP 1 GeoFenceRequired
                FROM Master_CategoryMaster 
                WHERE UserID = @UserID 
                AND CompanyID = @CompanyID
                ORDER BY CategoryID DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = Convert.ToInt32(userId);
                        cmd.Parameters.Add("@CompanyID", SqlDbType.Int).Value = companyId;

                        var result = cmd.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : 0; // Return actual value
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetGeofenceRequired Error");
                return -1; // Return -1 for error
            }
        }
        public IActionResult GETATTENDENCEDATA(int month, int year)
        {
            int companyId = int.Parse(User.FindFirstValue("CompanyID"));
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@UserID", userId, DbType.Int32);
                    parameters.Add("@CompanyID", companyId, DbType.Int32);
                    parameters.Add("@Month", month, DbType.Int32);
                    parameters.Add("@Year", year, DbType.Int32);

                    // Directly return whatever SP returns
                    var result = connection.Query( "GetMonthlyCalendarData", parameters, commandType: CommandType.StoredProcedure
                    ).ToList();

                    return Json(result);
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }
        public IActionResult GETLEAVESDATA(string startDate, string endDate)
        {
            int companyId = int.Parse(User.FindFirstValue("CompanyID"));
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    // Parse dates from string format (YYYY-MM-DD)
                    DateTime fromDate = DateTime.Parse(startDate);
                    DateTime toDate = DateTime.Parse(endDate);

                    var parameters = new DynamicParameters();
                    parameters.Add("@UserID", userId, DbType.Int32);
                    parameters.Add("@FromDate", fromDate, DbType.DateTime);
                    parameters.Add("@ToDate", toDate, DbType.DateTime);

                    // Query to get attendance data
                    var attendanceResult = connection.Query(@"
             SELECT COUNT(*) AS TotalRecords,
        SUM(CASE  WHEN LeaveType = 'F' THEN LeaveDays  ELSE 0  END) AS FullDay,
        SUM(CASE  WHEN LeaveType IN ('H','S') THEN LeaveDays ELSE 0 END) AS HalfDay,
        SUM(LeaveDays) AS TotalLeaveDays
        FROM [Leave_Application]WHERE UserID = @UserID AND Status = 'A'
        AND (FromDate BETWEEN @FromDate AND @ToDate OR ToDate BETWEEN @FromDate AND @ToDate
        OR (@FromDate BETWEEN FromDate AND ToDate));
            ", parameters).ToList();

                    return Json(attendanceResult);
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SaveAttendence([FromBody] ManualAttendance data)
        {
            if (data == null)
                return Json(new { success = false, message = "Invalid data" });

            try
            {
                string userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                string userNameClaim = User.FindFirstValue(ClaimTypes.Name);
                string fullNameClaim = User.FindFirstValue("FullName");
                string companyIdClaim = User.FindFirstValue("CompanyID");

                if (string.IsNullOrEmpty(userIdClaim) || string.IsNullOrEmpty(companyIdClaim))
                {
                    return Json(new { success = false, message = "Session expired. Please login again." });
                }

                int userId = Convert.ToInt32(userIdClaim);
                int companyId = Convert.ToInt32(companyIdClaim);

                TimeSpan punchTime = TimeSpan.Parse(data.Time);

                byte[] photoBytes = null;
                if (!string.IsNullOrEmpty(data.Photo))
                {
                    string base64 = data.Photo.Contains("base64,")
                        ? data.Photo.Split("base64,")[1]
                        : data.Photo;

                    photoBytes = Convert.FromBase64String(base64);
                }

                using (SqlConnection con = new SqlConnection(_connectionString))
                {
                    await con.OpenAsync();

                    string spName = data.Type == "I" ? "SP_MPunchIn" : "SP_MPunchOut";

                    using (SqlCommand cmd = new SqlCommand(spName, con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@CompanyID", SqlDbType.Int).Value = companyId;
                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                        string displayName =!string.IsNullOrEmpty(fullNameClaim) ? fullNameClaim :!string.IsNullOrEmpty(userNameClaim) ? userNameClaim : "Unknown";
                        cmd.Parameters.Add("@UserName", SqlDbType.VarChar, 50).Value = displayName;
                        cmd.Parameters.Add("@PunchTime", SqlDbType.Time).Value = punchTime;
                        cmd.Parameters.Add("@Photo", SqlDbType.VarBinary, -1).Value = photoBytes ?? (object)DBNull.Value;
                        cmd.Parameters.Add("@Location", SqlDbType.VarChar, 200).Value = string.IsNullOrEmpty(data.Location) ? (object)DBNull.Value : data.Location;
                        cmd.Parameters.Add("@PostingDate", SqlDbType.VarChar, 50).Value = string.IsNullOrEmpty(data.PostingDate) ? "null" : data.PostingDate;
                        cmd.Parameters.Add("@latitude", SqlDbType.VarChar, 50).Value = string.IsNullOrEmpty(data.Latitude) ? "0" : data.Latitude;
                        cmd.Parameters.Add("@longitude", SqlDbType.VarChar, 50).Value = string.IsNullOrEmpty(data.Longitude) ? "0" : data.Longitude;
                        cmd.Parameters.Add("@Flag", SqlDbType.VarChar, 1).Value =  string.IsNullOrEmpty(data.Flag) ? "" : data.Flag;
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
                return Json(new
                {
                    success = true,
                    message = data.Type == "I" ? "Punch In successful" : "Punch Out successful",
                    time = DateTime.Today.Add(punchTime).ToString("hh:mm tt"),
                    companyId = companyId,
                    userName = !string.IsNullOrEmpty(fullNameClaim) ? fullNameClaim : userNameClaim
                });
            }
            catch (SqlException sqlEx)
            {
                // ✅ This catches THROW / RAISERROR from stored procedure
                _logger.LogWarning(sqlEx, "Attendance business rule failed");

                return Json(new
                {
                    success = false,
                    message = sqlEx.Message   // 👈 exact message from SQL
                });
            }
            catch (Exception ex)
            {
                // ❌ Unknown / server-side error
                _logger.LogError(ex, "SaveAttendence Error");

                return Json(new
                {
                    success = false,
                    message = "Server error while saving attendance"
                });
            }
        }

        // Optional: Helper method to get all claims
        private Dictionary<string, string> GetAllUserClaims()
        {
            var claims = new Dictionary<string, string>();

            if (User?.Identity?.IsAuthenticated == true)
            {
                foreach (var claim in User.Claims)
                {
                    claims[claim.Type] = claim.Value;
                }
            }

            return claims;
        }

        // Optional: Extension method usage
        private string GetUserCompanyID()
        {
            return User.FindFirstValue("CompanyID") ?? "0";
        }

        private string GetUserFullName()
        {
            var fullName = User.FindFirstValue("FullName");
            return !string.IsNullOrEmpty(fullName) ? fullName : User.FindFirstValue(ClaimTypes.Name);
        }
    }

    // Model classes (same as before)
    public class SaveAttendanceRequest1
    {
        public string PunchType { get; set; } // "IN" or "OUT"
        public string PhotoBase64 { get; set; }
        public string Location { get; set; }
        public string Latitude { get; set; }
        public string Longitude { get; set; }
    }

    public class ManualAttendance
    {
        public int MPunchID { get; set; }
        public int CompanyID { get; set; }
        public int UserID { get; set; }
        public string? UserName { get; set; }
        public string? Time { get; set; }  
        public string Photo { get; set; }
        public string Location { get; set; }
        public string PostingDate { get; set; }
        public string Type { get; set; }
        public string Flag { get; set; }
        public string Latitude { get; set; }
        public int? LateMin { get; set; }  // Add this
        public int? EarlyMin { get; set; } // Add this
        public string Longitude { get; set; }
        public string CreatedByUId { get; set; }
        public DateTime CreatedOn { get; set; }
     }
    public class TodayAttendance
    {
        public string PunchTime { get; set; }   // HH:mm:ss
        public string PunchType { get; set; }   // I / O
    }
}