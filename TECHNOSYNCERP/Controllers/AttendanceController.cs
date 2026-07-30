using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using TECHNOSYNCERP.Models;
using TECHNOSYNCERP.Models.TECHNOSYNCERP.Models;
using static TECHNOSYNCERP.Controllers.EmployeeController;

namespace TECHNOSYNCERP.Controllers
{
    [Authorize]
    public class AttendanceController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;
        private readonly ILogger<AttendanceController> _logger;

        private readonly IHttpClientFactory _httpClientFactory;
        public AttendanceController(IConfiguration configuration, ILogger<AttendanceController> logger, IHttpClientFactory httpClientFactory)
        {
            _configuration = configuration;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _connectionString = _configuration.GetConnectionString("DefaultConnection") ??
                               _configuration.GetConnectionString("ErpConnection");
        }

        // ============ MAIN ATTENDANCE PAGE ============
        [MenuAuthorize("AP")]
        public IActionResult AttendancePunch()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                    return RedirectToAction("Login", "Account");

                int companyId = GetCompanyIdFromUser(userId);
                var userDetails = GetUserDetails(userId, companyId);

                if (userDetails == null)
                {
                    TempData["ErrorMessage"] = "User details not found";
                    return RedirectToAction("Index", "Home");
                }

                ViewBag.CompanyID = companyId;
                ViewBag.UserID = userId;
                ViewBag.FullName = userDetails?.FullName ?? "Employee";
                ViewBag.Department = userDetails?.Department ?? "";
                ViewBag.Designation = userDetails?.Designation ?? "";
                ViewBag.Shift = userDetails?.Shift ?? "";
                ViewBag.InTime = userDetails?.InTime ?? "";
                ViewBag.OutTime = userDetails?.OutTime ?? "";
                ViewBag.UPhoto = userDetails?.PhotoBase64;

                _logger.LogInformation($"Attendance page loaded for user: {userId}, Company: {companyId}");

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error loading attendance page: {ex.Message}");
                TempData["ErrorMessage"] = "Error loading attendance system";
                return RedirectToAction("Index", "Home");
            }
        }

        [MenuAuthorize("LA")]
        public IActionResult LeaveApplications()
        {

            return View();
        }

        public IActionResult BulkPostingForm()
        {

            return View();
        }

        [MenuAuthorize("SCE")]
        public IActionResult Confirmation()
        {

            return View();
        }

        [MenuAuthorize("MAP")]
        public IActionResult ManualAttendancePunch()
        {

            return View();
        }
        [MenuAuthorize("SN")]
        public IActionResult SalaryNotification()
        {

            return View();
        }
        [MenuAuthorize("EO")]
        public IActionResult EmployeeOuting()
        {

            return View();
        }
        [MenuAuthorize("BP")]
        public IActionResult BulkPosting()
        {

            return View();
        }

        public IActionResult MissPunch()
        {

            return View();
        }
        #region SalaryNotification

        public async Task<IActionResult> GETSALARYNOTIFICATIONS()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                string query = @"
                       SELECT * FROM Payroll_EmployeePayroll
 
                    ";

                var dataList = new List<Dictionary<string, object>>();

                await using SqlConnection con = new SqlConnection(connectionString);
                await using SqlCommand cmd = new SqlCommand(query, con);

                await con.OpenAsync();
                await using SqlDataReader rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string col = rdr.GetName(i);

                        if (rdr.IsDBNull(i))
                        {
                            row[col] = null;
                        }
                        else if (rdr.GetValue(i) is DateTime dt)
                        {
                            // Format करा "DD MMM YYYY" या format मध्ये
                            row[col] = dt.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
                        }
                        else
                        {
                            row[col] = rdr.GetValue(i);
                        }
                    }

                    dataList.Add(row);
                }

                return Json(dataList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GETSALARYNOTIFICATIONS failed");
                return StatusCode(500, ex.Message);
            }
        }
      


        #endregion

        #region Emp Outing

        public async Task<IActionResult> INSERTEmployeeOuting([FromBody] EmployeeOuting data)
        {

            string connectionString = _configuration.GetConnectionString("ErpConnection");


            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name);

            bool isInsert = false;

            try
            {
                Genrate_Query generator = new Genrate_Query();
                string query;

                if (data.OutPassID == 0)
                {
                    isInsert = true;

                    data.CreatedDate = DateTime.Now;
                    data.CreatedByUId = userId;
                    data.CreatedByUName = userName;
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;
                    data.OutPassID = 0;

                    query = generator.GenerateInsertQuery(data, "Emp_OutPass", "OutPassID");
                }
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Emp_OutPass",
                        "OutPassID",
                        data.OutPassID.ToString(),
                        ""
                    );
                }

                await using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    await using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new
                {
                    Success = true,
                    Message = isInsert ? "Outing saved successfully." : "Outing updated successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("A outing with the same code or name already exists.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
        public async Task<IActionResult> UPDATOUTING([FromBody] EmployeeOuting model)
        {
            try
            {
                if (model == null || model.OutPassID <= 0)
                {
                    return Json(new { success = false, message = "Invalid request" });
                }

                string query = @"
                    UPDATE Emp_OutPass
                    SET 
                        Status = @Status,
                        ApprRemark = @ApprRemark
                    WHERE OutPassID = @OutPassID";

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@OutPassID", model.OutPassID);
                        cmd.Parameters.AddWithValue("@Status", model.Status ?? "C");
                        cmd.Parameters.AddWithValue("@ApprRemark", model.ApprRemark ?? "");

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "outing request cancelled successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> GETCANCELLATIONREQUESTS()

        {

            try

            {

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                string query = @"SELECT * from Emp_CancelleaveRequests";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))

                {

                    await using (var cmd = new SqlCommand(query, con))

                    {

                        cmd.CommandTimeout = 300;

                        await con.OpenAsync();

                        await using (var rdr = await cmd.ExecuteReaderAsync())

                        {

                            while (await rdr.ReadAsync())

                            {

                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < rdr.FieldCount; i++)

                                {

                                    string columnName = rdr.GetName(i);

                                    object value = rdr.IsDBNull(i) ? "" : rdr.GetValue(i);

                                    if (value is DateTime dateValue)

                                    {

                                        if (dateValue.TimeOfDay == TimeSpan.Zero)

                                        {

                                            row[columnName] = dateValue.ToString("dd/MM/yyyy");

                                        }

                                        else

                                        {

                                            row[columnName] = dateValue.ToString("dd/MM/yyyy HH:mm:ss");

                                        }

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
        [HttpPost]
        public async Task<IActionResult> ADDCANCELLATIONREQUEST([FromBody] Emp_CancelleaveRequests data)
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name);

            try
            {
                // Check if cancellation request already exists for this leave
                string checkQuery = @"SELECT COUNT(*) FROM [HRSYNC].[dbo].[Emp_CancelleaveRequests] 
                            WHERE ID = @ID AND Status = 'P'";

                await using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    // Check existing request
                    await using (SqlCommand checkCmd = new SqlCommand(checkQuery, con))
                    {
                        checkCmd.Parameters.AddWithValue("@ID", data.ID);
                        int existingCount = (int)await checkCmd.ExecuteScalarAsync();

                        if (existingCount > 0)
                        {
                            return Json(new { success = false, message = "Cancellation request already exists for this leave." });
                        }
                    }

                    // Insert new cancellation request
                    Genrate_Query generator = new Genrate_Query();

                    data.CLRID = 0; // For new record
                    data.UserId = userId;
                    data.Status = "P"; // Pending
                    data.CreatedDate = DateTime.Now;
                    data.UpdatedDate = DateTime.Now;
                    data.CreatedByUId = userId;
                    data.CreatedByUName = userName;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    string query = generator.GenerateInsertQuery(data, "Emp_CancelleaveRequests", "CLRID");

                    await using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "Cancellation request submitted successfully." });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("A cancellation request with the same details already exists.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }


        public async Task<IActionResult> GETOUTPASS(string fromDate = null, string toDate = null)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

                // Base query
                string query = @"SELECT  EO.*,  U.FullName, CM.CompanyName,  UA.FullName AS ApprovedByName 
                         FROM Emp_OutPass EO 
                         INNER JOIN Users U ON EO.UserID = U.UserID  
                         INNER JOIN CompanyMaster CM ON EO.CompanyID = CM.CompanyID
                         LEFT JOIN Users UA ON EO.ApprovedBy = UA.UserID
                         WHERE EO.UserID = @userId";

                // Add CreatedDate filter conditions
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                    {
                        query += " AND EO.CreatedDate >= @FromDate";
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParse(toDate, out DateTime toDateParsed))
                    {
                        // Add one day to include the entire end date
                        query += " AND EO.CreatedDate <= @ToDate";
                    }
                }

                // Add ORDER BY at the end
                query += " ORDER BY EO.OutPassID DESC";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

                        // Add date parameters if they are valid
                        if (!string.IsNullOrEmpty(fromDate) && DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                        {
                            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDateParsed;
                        }

                        if (!string.IsNullOrEmpty(toDate) && DateTime.TryParse(toDate, out DateTime toDateParsed))
                        {
                            // Add one day to include the entire end date
                            cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDateParsed.AddDays(1);
                        }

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
                                        row[columnName] = boolValue ? 1 : 0;
                                    else if (value is DateTime dateValue)
                                    {
                                        if (dateValue.TimeOfDay == TimeSpan.Zero)
                                            row[columnName] = dateValue.ToString("dd/MM/yyyy");
                                        else
                                            row[columnName] = dateValue.ToString("dd/MM/yyyy HH:mm:ss");
                                    }
                                    else
                                        row[columnName] = value;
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
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        public async Task<IActionResult> DELETEOUTPASS(int id)

        {

            try

            {

                string query = "DELETE FROM Emp_OutPass WHERE OutPassID = @OutPassID";

                await using var con = new SqlConnection(

                    _configuration.GetConnectionString("ErpConnection"));

                await using var cmd = new SqlCommand(query, con);

                cmd.Parameters.Add("@OutPassID", SqlDbType.Int).Value = id;

                await con.OpenAsync();

                int rows = await cmd.ExecuteNonQueryAsync();

                if (rows == 0)

                {

                    return Json(new

                    {

                        success = false,

                        message = "OutPass not found."

                    });

                }

                return Json(new

                {

                    success = true,

                    message = "OutPass deleted successfully."

                });

            }

            catch (Exception ex)

            {

                return StatusCode(500, ex.Message);

            }

        }

        #endregion
        #region  Attendence Correction
     

        public IActionResult Attendace_CorrectionRequest()
        {

            return View();
        }
        public async Task<IActionResult> INSERTATTENDANCECORRECTION([FromBody] AttendanceCorrection data)
        {

            string connectionString = _configuration.GetConnectionString("ErpConnection");


            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name);

            bool isInsert = false;

            try
            {
                Genrate_Query generator = new Genrate_Query();
                string query;

                if (data.ID == 0)
                {
                    isInsert = true;

                    data.CreatedDate = DateTime.Now;
                    data.CreatedByUId = userId;
                    data.CreatedByUName = userName;
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;
                    data.ID = 0;

                    query = generator.GenerateInsertQuery(data, "Attendance_CorrectionRequests", "ID");
                }
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Attendance_CorrectionRequests",
                        "ID",
                        data.ID.ToString(),
                        ""
                    );
                }

                await using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    await using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new
                {
                    Success = true,
                    Message = isInsert ? "Request saved successfully." : "Request updated successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("A request with the same code or name already exists.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
        public async Task<IActionResult> UPDATECORRECTIONCANCELLATION([FromBody] AttendanceCorrection model)
        {
            try
            {
                if (model == null || model.ID <= 0)
                {
                    return Json(new { success = false, message = "Invalid request" });
                }

                string query = @"
            UPDATE Attendance_CorrectionRequests
            SET 
                Status = @Status,
                Rejection_Reason = @Rejection_Reason
            WHERE ID = @ID";

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@ID", model.ID);
                        cmd.Parameters.AddWithValue("@Status", model.Status ?? "C");
                        cmd.Parameters.AddWithValue("@Rejection_Reason",
                            string.IsNullOrEmpty(model.Rejection_Reason) ? (object)DBNull.Value : model.Rejection_Reason);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "Correction request cancelled successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> GETATTENDANCECORRECTION(string fromDate = null, string toDate = null)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                // Base query
                string query = @" SELECT ACR.*, U.UserID, U.FullName, UA.FullName AS ApprovedByName 
                         FROM Attendance_CorrectionRequests ACR 
                         INNER JOIN Users U ON ACR.UserID = U.UserID 
                         LEFT JOIN Users UA ON ACR.Approved_By = UA.UserID 
                         WHERE ACR.UserID = @userId";

                // Add CreatedDate filter conditions
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                    {
                        query += " AND ACR.CreatedDate >= @FromDate";
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParse(toDate, out DateTime toDateParsed))
                    {
                        // Add one day to include the entire end date
                        query += " AND ACR.CreatedDate <= @ToDate";
                    }
                }

                // Add ORDER BY at the end
                query += " ORDER BY ACR.ID DESC";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@userId", Convert.ToInt32(userId));

                        // Add date parameters if they are valid
                        if (!string.IsNullOrEmpty(fromDate) && DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                        {
                            cmd.Parameters.AddWithValue("@FromDate", fromDateParsed);
                        }

                        if (!string.IsNullOrEmpty(toDate) && DateTime.TryParse(toDate, out DateTime toDateParsed))
                        {
                            // Add one day to include the entire end date
                            cmd.Parameters.AddWithValue("@ToDate", toDateParsed.AddDays(1));
                        }

                        await con.OpenAsync();

                        await using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            while (await rdr.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    string columnName = rdr.GetName(i);
                                    object value = rdr.IsDBNull(i) ? "" : rdr.GetValue(i);

                                    if (value is DateTime dateValue)
                                    {
                                        if (dateValue.TimeOfDay == TimeSpan.Zero)
                                        {
                                            row[columnName] = dateValue.ToString("dd/MM/yyyy");
                                        }
                                        else
                                        {
                                            row[columnName] = dateValue.ToString("dd/MM/yyyy HH:mm:ss");
                                        }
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
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> DELETEATTENDANCECORRECTION(int id)

        {

            try

            {

                string query = "DELETE FROM Attendance_CorrectionRequests WHERE ID = @ID";

                await using var con = new SqlConnection(

                    _configuration.GetConnectionString("ErpConnection"));

                await using var cmd = new SqlCommand(query, con);

                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;

                await con.OpenAsync();

                int rows = await cmd.ExecuteNonQueryAsync();

                if (rows == 0)

                {

                    return Json(new

                    {

                        success = false,

                        message = "Correction Request not found."

                    });

                }

                return Json(new

                {

                    success = true,

                    message = "Correction Request deleted successfully."

                });

            }

            catch (Exception ex)

            {

                return StatusCode(500, ex.Message);

            }

        }
        #endregion


        // ============ CHECK DUPLICATE PUNCH ============
        public IActionResult CheckDuplicatePunch(string type)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var companyId = GetCompanyIdFromUser(userId);

                _logger.LogInformation($"Checking duplicate punch for user: {userId}, Type: {type}");

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = @"
                        SELECT TOP 1 
                            PunchID,
                            CONVERT(varchar, Time, 108) as PunchTime
                        FROM AttendancePunch 
                        WHERE CompanyID = @CompanyID 
                        AND UserID = @UserID 
                        AND Type = @Type 
                        AND CONVERT(date, Time) = CONVERT(date, GETDATE())
                        ORDER BY Time DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        cmd.Parameters.AddWithValue("@Type", type);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string punchTime = reader["PunchTime"]?.ToString();
                                return Json(new
                                {
                                    duplicate = true,
                                    punchTime = punchTime,
                                    message = $"You have already {type} today at {punchTime}"
                                });
                            }
                        }
                    }

                    return Json(new { duplicate = false });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error checking duplicate punch: {ex.Message}");
                return Json(new { duplicate = false, error = ex.Message });
            }
        }

        #region manualattendatncepunch
        [HttpPost]
        public async Task<IActionResult> BulkUpdateAttendance([FromBody] BulkAttendanceRequest request)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest(new { success = false, message = "Invalid request data" });
                }

                if (request.CompanyID <= 0)
                {
                    return BadRequest(new { success = false, message = "Invalid Company ID" });
                }

                if (string.IsNullOrEmpty(request.AttendanceType) ||
                    (request.AttendanceType != "I" && request.AttendanceType != "O"))
                {
                    return BadRequest(new { success = false, message = "Invalid Attendance Type. Must be 'I' or 'O'" });
                }

                _logger.LogInformation($"Starting bulk attendance update for CompanyID: {request.CompanyID}, Date: {request.AttendanceDate}, Type: {request.AttendanceType}");

                var summary = new BulkAttendanceSummary();
                var details = new List<BulkAttendanceResult>();

                using (var connection = new SqlConnection(_connectionString))
                {
                    using (var command = new SqlCommand("usp_BulkUpdateManualAttendance", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.AddWithValue("@CompanyID", request.CompanyID);
                        command.Parameters.AddWithValue("@AttendanceDate", request.AttendanceDate);
                        command.Parameters.AddWithValue("@AttendanceTime", request.AttendanceTime);
                        command.Parameters.AddWithValue("@AttendanceType", request.AttendanceType);

                        await connection.OpenAsync();

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            // Read summary results (first result set) - Now has 5 columns
                            if (await reader.ReadAsync())
                            {
                                summary = new BulkAttendanceSummary
                                {
                                    SuccessCount = reader.GetInt32(0),
                                    UpdatedCount = reader.GetInt32(1),
                                    FailCount = reader.GetInt32(2),
                                    SkippedCount = reader.GetInt32(3),
                                    TotalProcessed = reader.GetInt32(4)
                                };
                            }

                            // Move to next result set for detailed results
                            if (await reader.NextResultAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    details.Add(new BulkAttendanceResult
                                    {
                                        UserID = reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                                        UserName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                        Status = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                        Message = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                        Action = "" // Not used in this version
                                    });
                                }
                            }
                        }
                    }
                }

                _logger.LogInformation($"Bulk update completed. Success: {summary.SuccessCount}, Updated: {summary.UpdatedCount}, Failed: {summary.FailCount}, Skipped: {summary.SkippedCount}");

                return Ok(new
                {
                    success = true,
                    data = summary,
                    details = details
                });
            }
            catch (SqlException sqlEx)
            {
                _logger.LogError(sqlEx, "SQL Error in bulk attendance update");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Database error occurred",
                    error = sqlEx.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk attendance update");
                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while processing the bulk update",
                    error = ex.Message
                });
            }
        }
        public class BulkAttendanceRequest
        {
            public int CompanyID { get; set; }
            public DateTime AttendanceDate { get; set; }
            public TimeSpan AttendanceTime { get; set; }
            public string AttendanceType { get; set; }
        }

        public class BulkAttendanceSummary
        {
            public int SuccessCount { get; set; }
            public int UpdatedCount { get; set; }
            public int FailCount { get; set; }
            public int SkippedCount { get; set; }
            public int TotalProcessed { get; set; }
        }

        public class BulkAttendanceResult
        {
            public int UserID { get; set; }
            public string UserName { get; set; }
            public string Status { get; set; }
            public string Message { get; set; }
            public string Action { get; set; }
        }
        public async Task<IActionResult> SaveManualAttendence([FromBody] ManualAttendance data)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            try
            {
                // Validate required fields
                if (string.IsNullOrEmpty(data.Type))
                    return Json(new { Success = false, Message = "Type is required" });

                if (string.IsNullOrEmpty(data.Time))
                    return Json(new { Success = false, Message = "Time is required" });

                // Convert Type
                if (data.Type == "IN") data.Type = "I";
                if (data.Type == "OUT") data.Type = "O";

                data.CreatedOn = DateTime.Now;
                data.CreatedByUId = userId;
                data.Photo = null;
                data.Type = data.Type.Length > 1 ? data.Type.Substring(0, 1) : data.Type;

                // Parse posting date and time
                DateTime postingDate = DateTime.TryParse(data.PostingDate, out var pDate) ? pDate : data.CreatedOn.Date;
                data.PostingDate = postingDate.ToString("yyyy-MM-dd");
                TimeSpan actualTime = TimeSpan.Parse(data.Time);

                // ========== CALCULATE LATE MIN AND EARLY MIN ==========
                (TimeSpan shiftStartTime, TimeSpan shiftEndTime, int gracePeriod) = await GetShiftTiming(data.CompanyID, data.UserID, postingDate);

                // Calculate minutes based on punch type
                if (data.Type == "I") // Check-In
                {
                    double minutesDifference = (actualTime - shiftStartTime).TotalMinutes;

                    if (minutesDifference > gracePeriod)
                    {
                        data.LateMin = (int)Math.Round(minutesDifference - gracePeriod);
                        data.EarlyMin = 0;
                    }
                    else if (minutesDifference < 0)
                    {
                        data.EarlyMin = (int)Math.Round(Math.Abs(minutesDifference));
                        data.LateMin = 0;
                    }
                    else
                    {
                        data.EarlyMin = data.LateMin = 0;
                    }
                }
                else if (data.Type == "O") // Check-Out
                {
                    double minutesDifference = (actualTime - shiftEndTime).TotalMinutes;

                    if (minutesDifference < 0)
                    {
                        data.EarlyMin = (int)Math.Round(Math.Abs(minutesDifference));
                        data.LateMin = 0;
                    }
                    else if (minutesDifference > 0)
                    {
                        data.LateMin = (int)Math.Round(minutesDifference);
                        data.EarlyMin = 0;
                    }
                    else
                    {
                        data.EarlyMin = data.LateMin = 0;
                    }
                }
                else
                {
                    data.EarlyMin = data.LateMin = 0;
                }

                // ========== SAVE TO DATABASE ==========
                Genrate_Query generator = new Genrate_Query();
                string query = data.MPunchID == 0
                    ? generator.GenerateInsertQuery(data, "[ManualAttendancePunch]", "MPunchID")
                    : generator.GenerateUpdateQuery(data, "[ManualAttendancePunch]", "MPunchID", data.MPunchID.ToString(), "");

                using (var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();
                    using (var cmd = new SqlCommand(query, con))
                    {
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { Success = true, Message = "Attendance record saved successfully.", EarlyMin = data.EarlyMin, LateMin = data.LateMin });
            }
            catch (SqlException sqlEx) when (sqlEx.Number == 8152)
            {
                return StatusCode(500, new { Success = false, Message = "Data too long for database column.", Error = sqlEx.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = "An error occurred.", Error = ex.Message });
            }
        }

        private async Task<(TimeSpan ShiftStartTime, TimeSpan ShiftEndTime, int GracePeriod)> GetShiftTiming(int companyId, int userId, DateTime postingDate)
        {
            // Default values
            TimeSpan shiftStartTime = new TimeSpan(9, 0, 0);
            TimeSpan shiftEndTime = new TimeSpan(18, 0, 0);
            int gracePeriod = 0;

            using (var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
            {
                await con.OpenAsync();

                // STEP 1: Check Shift Roster for employee on this date
                string rosterQuery = @"
            SELECT TOP 1 InTime, OutTime 
            FROM Master_ShiftRoster 
            WHERE CompanyID = @CompanyID
                AND UserID = @UserID
                AND IsActive = 1
                AND (
                    CAST(RosterDate AS DATE) = CAST(@RosterDate AS DATE)
                    OR (
                        WeekNumber = 0
                        AND RosterMonth = MONTH(@RosterDate)
                        AND RosterYear = YEAR(@RosterDate)
                    )
                )
            ORDER BY CASE 
                WHEN CAST(RosterDate AS DATE) = CAST(@RosterDate AS DATE) THEN 1
                ELSE 2
            END";

                using (var cmd = new SqlCommand(rosterQuery, con))
                {
                    cmd.Parameters.AddWithValue("@CompanyID", companyId);
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    cmd.Parameters.AddWithValue("@RosterDate", postingDate);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            shiftStartTime = reader.GetTimeSpan(reader.GetOrdinal("InTime"));
                            shiftEndTime = reader.GetTimeSpan(reader.GetOrdinal("OutTime"));
                            return (shiftStartTime, shiftEndTime, gracePeriod);
                        }
                    }
                }

                // STEP 2: No shift roster found, get company's default shift
                string companyShiftQuery = @"
            SELECT OfficeStartTime, OfficeEndTime 
            FROM CompanyMaster 
            WHERE CompanyID = @CompanyID AND IsActive = 1";

                using (var cmd = new SqlCommand(companyShiftQuery, con))
                {
                    cmd.Parameters.AddWithValue("@CompanyID", companyId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            shiftStartTime = reader.GetTimeSpan(reader.GetOrdinal("OfficeStartTime"));
                            shiftEndTime = reader.GetTimeSpan(reader.GetOrdinal("OfficeEndTime"));
                        }
                    }
                }
            }

            return (shiftStartTime, shiftEndTime, gracePeriod);
        }

        private async Task CalculateMinutes(ManualAttendance data)
        {
            try
            {
                // Parse dates and times
                DateTime postingDate = DateTime.TryParse(data.PostingDate, out var pDate) ? pDate : data.CreatedOn.Date;
                TimeSpan punchTime = TimeSpan.Parse(data.Time);

                TimeSpan? shiftIn = null;
                TimeSpan? shiftOut = null;

                // Get shift timing using separate connection
                using (var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    string shiftSql = @"
                SELECT TOP 1 InTime, OutTime FROM [Master_ShiftRoster] 
                WHERE UserID = @UserID AND RosterDate = @PostingDate AND IsActive = 1
                UNION ALL
                SELECT TOP 1 InTime, OutTime FROM [Master_ShiftRoster] 
                WHERE UserID = @UserID 
                AND WeekNumber = DATEPART(WEEK, @PostingDate) - DATEPART(WEEK, DATEFROMPARTS(YEAR(@PostingDate), MONTH(@PostingDate), 1)) + 1
                AND RosterMonth = MONTH(@PostingDate) 
                AND RosterYear = YEAR(@PostingDate) 
                AND IsActive = 1";

                    await con.OpenAsync();
                    using (var cmd = new SqlCommand(shiftSql, con))
                    {
                        cmd.Parameters.AddWithValue("@UserID", data.UserID);
                        cmd.Parameters.AddWithValue("@PostingDate", postingDate.Date);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                shiftIn = reader["InTime"] as TimeSpan?;
                                shiftOut = reader["OutTime"] as TimeSpan?;
                            }
                        }
                    }
                }

                // Calculate minutes based on shift timing
                if (shiftIn.HasValue && shiftOut.HasValue)
                {
                    if (data.Type == "I") // IN Punch
                    {
                        data.LateMin = punchTime > shiftIn.Value ? (int)(punchTime - shiftIn.Value).TotalMinutes : 0;
                        data.EarlyMin = 0;
                    }
                    else if (data.Type == "O") // OUT Punch
                    {
                        data.EarlyMin = punchTime < shiftOut.Value ? (int)(shiftOut.Value - punchTime).TotalMinutes : 0;
                        data.LateMin = 0;
                    }
                }
                else
                {
                    data.LateMin = 0;
                    data.EarlyMin = 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calculating minutes: {ex.Message}");
                data.LateMin = 0;
                data.EarlyMin = 0;
            }
        }
        public async Task<IActionResult> GetManualAttendance(int? CompanyID = null, string StartDate = null, string EndDate = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            try
            {
                string query = @"
        SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
        
        SELECT  mp.MPunchID, mp.CompanyID, mp.UserID, u.FullName AS UserName,
                CONVERT(varchar(8), mp.Time, 108) AS Time, mp.Photo, mp.Location,
                CONVERT(varchar(10), mp.PostingDate, 120) AS PostingDate, mp.Type, mp.Flag,
                CAST(mp.Latitude AS varchar(50)) AS Latitude,
                CAST(mp.Longitude AS varchar(50)) AS Longitude, mp.CreatedOn
        FROM ManualAttendancePunch mp WITH (NOLOCK)
        LEFT JOIN Users u WITH (NOLOCK) ON mp.UserID = u.UserID
        WHERE
        (
            mp.CreatedByUId = @userId
            OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = mp.CreatedByUId AND CreatedUserID = @userId)
            OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = mp.CompanyID AND UserID = @userId)
            OR EXISTS (SELECT 1 FROM CompanyMaster WITH (NOLOCK) WHERE CompanyID = mp.CompanyID AND CreatedByUId = @userId)
        )";

                var parameters = new List<SqlParameter> { new SqlParameter("@userId", userId) };

                if (CompanyID.HasValue && CompanyID.Value > 0)
                {
                    query += " AND mp.CompanyID = @CompanyID";
                    parameters.Add(new SqlParameter("@CompanyID", CompanyID.Value));
                }

                if (!string.IsNullOrWhiteSpace(StartDate))
                {
                    query += " AND CAST(mp.PostingDate AS DATE) >= @StartDate";
                    parameters.Add(new SqlParameter("@StartDate", Convert.ToDateTime(StartDate)));
                }

                if (!string.IsNullOrWhiteSpace(EndDate))
                {
                    query += " AND CAST(mp.PostingDate AS DATE) <= @EndDate";
                    parameters.Add(new SqlParameter("@EndDate", Convert.ToDateTime(EndDate)));
                }

                query += " ORDER BY mp.CreatedOn DESC OPTION (RECOMPILE);";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(_connectionString))
                await using (var cmd = new SqlCommand(query, con))
                {
                    cmd.CommandTimeout = 30;
                    cmd.Parameters.AddRange(parameters.ToArray());

                    await con.OpenAsync();
                    await using (var rdr = await cmd.ExecuteReaderAsync())
                    {
                        while (await rdr.ReadAsync())
                        {
                            var row = new Dictionary<string, object>();
                            for (int i = 0; i < rdr.FieldCount; i++)
                            {
                                string columnName = rdr.GetName(i);
                                object value = rdr.IsDBNull(i) ? "" : rdr.GetValue(i);

                                if (value is DateTime dateValue && dateValue.TimeOfDay == TimeSpan.Zero)
                                {
                                    row[columnName] = dateValue.ToString("dd/MM/yyyy");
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

                return Json(new { success = true, data = dataList });
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                _logger.LogWarning(ex, "Timeout in GetManualAttendance for user {UserId}", userId);
                return StatusCode(408, new { success = false, message = "Request timeout, please try again with filters." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetManualAttendance failed for user {UserId}", userId);
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Error retrieving attendance records: {ex.Message}"
                });
            }
        }

        public async Task<IActionResult> DeleteManualAttendancePunch([FromBody] DeleteRequest request)
        {
            try
            {
              
                if (string.IsNullOrEmpty(request?.Id))
                {
                    Console.WriteLine("ID is null or empty");
                    return BadRequest(new { success = false, message = "ID is required" });
                }

                string query = @"DELETE FROM ManualAttendancePunch WHERE MPunchID = @Id";

                await using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
                await using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Id", request.Id);

                await con.OpenAsync();
                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound(new { success = false, message = "Record not found" });
                }
                return Ok(new { success = true, message = "Attendance record deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting attendance record");
                return StatusCode(500, new { success = false, message = "An error occurred while deleting the record" });
            }
        }

        public class DeleteRequest
        {
            public string Id { get; set; }
        }


        // Delete manual attendance


        #endregion

        #region  Miss Punch
        public async Task<IActionResult> INSERTMISSPUNCH([FromBody] MissPunch data)
        {

            string connectionString = _configuration.GetConnectionString("ErpConnection");


            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name);

            bool isInsert = false;

            try
            {
                Genrate_Query generator = new Genrate_Query();
                string query;

                if (data.ID == 0)
                {
                    isInsert = true;

                    data.CreatedDate = DateTime.Now;
                    data.CreatedByUId = userId;
                    data.CreatedByUName = userName;
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;
                    data.ID = 0;

                    query = generator.GenerateInsertQuery(data, "Emp_MissPunch", "ID");
                }
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Emp_MissPunch",
                        "ID",
                        data.ID.ToString(),
                        ""
                    );
                }

                await using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    await using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new
                {
                    Success = true,
                    Message = isInsert ? "Request saved successfully." : "Request updated successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("A request with the same code or name already exists.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
        public async Task<IActionResult> GETMISSPUNCH(string fromDate = null, string toDate = null)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                // Base query
                string query = @" SELECT ACR.*, U.UserID, U.FullName, UA.FullName AS ApprovedByName 
                   FROM Emp_MissPunch ACR 
                   INNER JOIN Users U ON ACR.UserID = U.UserID 
                   LEFT JOIN Users UA ON ACR.Approved_By = UA.UserID 
                   WHERE ACR.UserID = @userId";

                // Add CreatedDate filter conditions
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                    {
                        query += " AND ACR.CreatedDate >= @FromDate";
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParse(toDate, out DateTime toDateParsed))
                    {
                        // Add one day to include the entire end date
                        query += " AND ACR.CreatedDate <= @ToDate";
                    }
                }

                // Add ORDER BY at the end
                query += " ORDER BY ACR.ID DESC";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@userId", Convert.ToInt32(userId));

                        // Add date parameters if they are valid
                        if (!string.IsNullOrEmpty(fromDate) && DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                        {
                            cmd.Parameters.AddWithValue("@FromDate", fromDateParsed);
                        }

                        if (!string.IsNullOrEmpty(toDate) && DateTime.TryParse(toDate, out DateTime toDateParsed))
                        {
                            // Add one day to include the entire end date
                            cmd.Parameters.AddWithValue("@ToDate", toDateParsed.AddDays(1));
                        }

                        await con.OpenAsync();

                        await using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            while (await rdr.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    string columnName = rdr.GetName(i);
                                    object value = rdr.IsDBNull(i) ? "" : rdr.GetValue(i);

                                    if (value is DateTime dateValue)
                                    {
                                        if (dateValue.TimeOfDay == TimeSpan.Zero)
                                        {
                                            row[columnName] = dateValue.ToString("dd/MM/yyyy");
                                        }
                                        else
                                        {
                                            row[columnName] = dateValue.ToString("dd/MM/yyyy HH:mm:ss");
                                        }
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
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEMISSPUNCH([FromBody] int id)

        {

            try

            {

                string query = "DELETE FROM Emp_MissPunch WHERE ID = @ID";

                await using var con = new SqlConnection(

                    _configuration.GetConnectionString("ErpConnection"));

                await using var cmd = new SqlCommand(query, con);

                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;

                await con.OpenAsync();

                int rows = await cmd.ExecuteNonQueryAsync();

                if (rows == 0)

                {

                    return Json(new

                    {

                        success = false,

                        message = "Correction Request not found."

                    });

                }

                return Json(new

                {

                    success = true,

                    message = "Correction Request deleted successfully."

                });

            }

            catch (Exception ex)

            {

                return StatusCode(500, ex.Message);

            }

        }
        #endregion
        // ============ GET USER PHOTO FROM DATABASE ============

        public IActionResult GetUserPhoto()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var companyId = GetCompanyIdFromUser(userId);

                _logger.LogInformation($"Getting photo for user: {userId}");

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = @"
                        SELECT FullName, UPhoto 
                        FROM Users 
                        WHERE UserID = @UserID 
                        AND CompanyID = @CompanyID
                        AND UPhoto IS NOT NULL";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                if (reader["UPhoto"] != DBNull.Value)
                                {
                                    byte[] photoBytes = (byte[])reader["UPhoto"];

                                    if (photoBytes != null && photoBytes.Length > 1000)
                                    {
                                        string photoBase64 = Convert.ToBase64String(photoBytes);

                                        return Json(new
                                        {
                                            success = true,
                                            photoBase64 = $"data:image/jpeg;base64,{photoBase64}",
                                            fullName = reader["FullName"]?.ToString(),
                                            size = photoBytes.Length
                                        });
                                    }
                                }
                            }
                        }
                    }
                }

                return Json(new
                {
                    success = false,
                    message = "No photo found in database"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetUserPhoto error: {ex.Message}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ============ COMPARE FACES (STRAIGHT COMPARISON) ============
        [HttpPost]
        public IActionResult CompareFaces([FromBody] CompareFacesRequest request)
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var companyId = request.CompanyID;

                _logger.LogInformation($"Face comparison for user: {currentUserId}");

                // Security check
                if (request.UserID != currentUserId)
                {
                    return Json(new { success = false, message = "Unauthorized access" });
                }

                if (string.IsNullOrEmpty(request.CapturedImage) || string.IsNullOrEmpty(request.StoredImage))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Images missing",
                        confidence = 0
                    });
                }

                // Convert base64 to bytes
                byte[] capturedBytes = CleanBase64ToBytes(request.CapturedImage);
                byte[] storedBytes = CleanBase64ToBytes(request.StoredImage);

                if (capturedBytes == null || storedBytes == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Invalid image data",
                        confidence = 0
                    });
                }

                // Compare faces using SIMPLE method
                double confidence = SimpleFaceComparison(storedBytes, capturedBytes);
                double confidencePercent = Math.Round(confidence * 100, 2);

                stopwatch.Stop();

                _logger.LogInformation($"Comparison result: {confidencePercent}% in {stopwatch.ElapsedMilliseconds}ms");

                return Json(new
                {
                    success = true,
                    confidence = confidencePercent,
                    recognized = confidence >= 0.65,
                    message = confidence >= 0.65 ?
                        $"Face match: {confidencePercent}%" :
                        $"Low match: {confidencePercent}% (65% required)",
                    comparisonTime = stopwatch.ElapsedMilliseconds
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"CompareFaces error: {ex.Message}");
                return Json(new
                {
                    success = false,
                    message = $"Error: {ex.Message}",
                    confidence = 0
                });
            }
        }

        // ============ SIMPLE FACE COMPARISON ALGORITHM ============
        private double SimpleFaceComparison(byte[] storedImageBytes, byte[] capturedImageBytes)
        {
            try
            {
                // Quick validation
                if (storedImageBytes == null || capturedImageBytes == null)
                    return 0.3;

                if (storedImageBytes.Length < 2000 || capturedImageBytes.Length < 2000)
                    return 0.4;

                // Convert to images
                Image storedImage = null;
                Image capturedImage = null;

                try
                {
                    storedImage = ByteArrayToImage(storedImageBytes);
                    capturedImage = ByteArrayToImage(capturedImageBytes);
                }
                catch
                {
                    return 0.4;
                }

                using (storedImage)
                using (capturedImage)
                {
                    // Resize to standard size for comparison
                    int comparisonSize = 200;

                    using var resizedStored = ResizeImage(storedImage, comparisonSize, comparisonSize);
                    using var resizedCaptured = ResizeImage(capturedImage, comparisonSize, comparisonSize);

                    using var bmpStored = new Bitmap(resizedStored);
                    using var bmpCaptured = new Bitmap(resizedCaptured);

                    // Method 1: Basic Pixel Similarity (60%)
                    double pixelScore = CalculatePixelSimilarity(bmpStored, bmpCaptured);

                    // Method 2: Brightness Comparison (40%)
                    double brightnessScore = CalculateBrightnessSimilarity(bmpStored, bmpCaptured);

                    // Combined score
                    double finalScore = (pixelScore * 0.6) + (brightnessScore * 0.4);

                    // Apply face-specific adjustments
                    return AdjustForFaceMatching(finalScore);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"SimpleFaceComparison error: {ex.Message}");
                return 0.5;
            }
        }

        // ============ PIXEL SIMILARITY CALCULATION ============
        private double CalculatePixelSimilarity(Bitmap bmp1, Bitmap bmp2)
        {
            int similarPixels = 0;
            int totalPixels = 0;
            int threshold = 50; // Color difference threshold

            // Sample every 3rd pixel for speed
            for (int x = 0; x < bmp1.Width; x += 3)
            {
                for (int y = 0; y < bmp1.Height; y += 3)
                {
                    var pixel1 = bmp1.GetPixel(x, y);
                    var pixel2 = bmp2.GetPixel(x, y);

                    // Calculate color difference
                    int diff = Math.Abs(pixel1.R - pixel2.R) +
                               Math.Abs(pixel1.G - pixel2.G) +
                               Math.Abs(pixel1.B - pixel2.B);

                    // If difference is small, consider it similar
                    if (diff < threshold)
                        similarPixels++;

                    totalPixels++;
                }
            }

            if (totalPixels == 0) return 0.5;

            return (double)similarPixels / totalPixels;
        }

        // ============ BRIGHTNESS SIMILARITY ============
        private double CalculateBrightnessSimilarity(Bitmap bmp1, Bitmap bmp2)
        {
            double brightness1 = CalculateAverageBrightness(bmp1);
            double brightness2 = CalculateAverageBrightness(bmp2);

            // Calculate brightness difference (0-1 scale)
            double brightnessDiff = Math.Abs(brightness1 - brightness2) / 255.0;

            // Convert to similarity score
            return 1 - brightnessDiff;
        }

        private double CalculateAverageBrightness(Bitmap bmp)
        {
            long totalBrightness = 0;
            int pixelCount = 0;

            for (int x = 0; x < bmp.Width; x += 2)
            {
                for (int y = 0; y < bmp.Height; y += 2)
                {
                    var pixel = bmp.GetPixel(x, y);
                    // Calculate brightness using standard formula
                    totalBrightness += (int)(pixel.R * 0.299 + pixel.G * 0.587 + pixel.B * 0.114);
                    pixelCount++;
                }
            }

            return pixelCount > 0 ? totalBrightness / (double)pixelCount : 128;
        }

        // ============ FACE MATCHING ADJUSTMENT ============
        private double AdjustForFaceMatching(double score)
        {
            // Real-world face matching adjustments
            if (score > 0.85)
                return Math.Min(0.99, score * 1.05); // Boost high matches
            else if (score > 0.70)
                return score; // Keep good matches
            else if (score > 0.50)
                return score * 0.9; // Reduce medium matches
            else
                return score * 0.7; // Reduce poor matches
        }


        // ============ SAVE ATTENDANCE ============
        [HttpPost]
        public IActionResult SaveAttendance([FromBody] SaveAttendanceRequest request)
        {
            try
            {
                var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var companyId = request.CompanyID;

                _logger.LogInformation($"Saving attendance for: {currentUserId}, Type: {request.Type}");

                // SECURITY CHECK
                if (request.UserID != currentUserId)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Unauthorized! You can only mark your own attendance."
                    });
                }

                if (string.IsNullOrEmpty(request.CapturedImage))
                {
                    return Json(new { success = false, message = "Please capture photo first" });
                }

                // Convert captured image
                byte[] capturedBytes = CleanBase64ToBytes(request.CapturedImage);
                if (capturedBytes == null)
                {
                    return Json(new { success = false, message = "Invalid photo data" });
                }

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // CHECK DUPLICATE PUNCH
                    var duplicateQuery = @"
                        SELECT COUNT(*) 
                        FROM AttendancePunch 
                        WHERE CompanyID = @CompanyID 
                        AND UserID = @UserID 
                        AND Type = @Type 
                        AND CONVERT(date, Time) = CONVERT(date, GETDATE())";

                    using (var duplicateCmd = new SqlCommand(duplicateQuery, conn))
                    {
                        duplicateCmd.Parameters.AddWithValue("@CompanyID", companyId);
                        duplicateCmd.Parameters.AddWithValue("@UserID", currentUserId);
                        duplicateCmd.Parameters.AddWithValue("@Type", request.Type);

                        var duplicateCount = (int)duplicateCmd.ExecuteScalar();
                        if (duplicateCount > 0)
                        {
                            return Json(new
                            {
                                success = false,
                                message = $"You have already {request.Type} today"
                            });
                        }
                    }

                    // GET STORED PHOTO AND CALCULATE CONFIDENCE
                    var storedPhotoData = GetUserPhotoBinary(currentUserId, companyId);
                    double confidence = 0.0;

                    if (storedPhotoData != null && storedPhotoData.PhotoBytes != null)
                    {
                        confidence = SimpleFaceComparison(storedPhotoData.PhotoBytes, capturedBytes);
                        confidence = Math.Round(confidence, 4);
                    }
                    else
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Face not registered. Contact admin."
                        });
                    }

                    // CHECK MINIMUM 65% REQUIREMENT
                    if (confidence < 0.65)
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"Face match {Math.Round(confidence * 100, 1)}%. Minimum 65% required.",
                            confidence = Math.Round(confidence * 100, 1),
                            recognized = false
                        });
                    }

                    // GENERATE UNIQUE PUNCH ID
                    string punchId = $"PUNCH{DateTime.Now:yyyyMMddHHmmssfff}{new Random().Next(1000, 9999)}";

                    // CONVERT PHOTO FOR STORAGE
                    byte[] photoBytes = CleanBase64ToBytes(request.Photo);
                    if (photoBytes == null || photoBytes.Length == 0)
                    {
                        return Json(new { success = false, message = "Invalid photo data" });
                    }

                    // LOCATION DATA
                    var locationData = new LocationData
                    {
                        Address = request.Location ?? "Unknown Location",
                        Coordinates = request.Coordinates ?? "0,0",
                        Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        DeviceInfo = Request.Headers["User-Agent"].ToString()
                    };

                    // INSERT ATTENDANCE RECORD
                    string insertQuery = @"
                        INSERT INTO AttendancePunch 
                        (CompanyID, PunchID, UserID, UserName, Time, Photo, Location, Type, CreatedOn, Confidence, DeviceInfo)
                        VALUES 
                        (@CompanyID, @PunchID, @UserID, @UserName, GETDATE(), @Photo, @Location, @Type, GETDATE(), @Confidence, @DeviceInfo)";

                    using (var cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);
                        cmd.Parameters.AddWithValue("@PunchID", punchId);
                        cmd.Parameters.AddWithValue("@UserID", currentUserId);
                        cmd.Parameters.AddWithValue("@UserName", request.UserName);
                        cmd.Parameters.AddWithValue("@Photo", photoBytes);
                        cmd.Parameters.AddWithValue("@Location", JsonSerializer.Serialize(locationData));
                        cmd.Parameters.AddWithValue("@Type", request.Type);
                        cmd.Parameters.AddWithValue("@Confidence", confidence);
                        cmd.Parameters.AddWithValue("@DeviceInfo", locationData.DeviceInfo);

                        int rows = cmd.ExecuteNonQuery();

                        if (rows > 0)
                        {
                            _logger.LogInformation($"Attendance saved: {punchId}, Confidence: {Math.Round(confidence * 100, 1)}%");

                            return Json(new
                            {
                                success = true,
                                message = $"✅ {request.Type} saved successfully!",
                                punchId = punchId,
                                time = DateTime.Now.ToString("HH:mm:ss"),
                                date = DateTime.Now.ToString("dd-MM-yyyy"),
                                confidence = Math.Round(confidence * 100, 1) + "%",
                                recognized = true
                            });
                        }
                    }
                }

                return Json(new { success = false, message = "Failed to save attendance" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Save attendance error: {ex.Message}");
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // ============ GET TODAY'S ATTENDANCE RECORDS ============
        [HttpGet]
        public IActionResult GetTodayAttendance()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var companyId = GetCompanyIdFromUser(userId);

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT PunchID, Type,CONVERT(varchar, Time, 108) as PunchTime, Location,Confidence,Photo
                        FROM AttendancePunch 
                        WHERE CompanyID = @CompanyID 
                        AND UserID = @UserID 
                        AND CONVERT(date, Time) = CONVERT(date, GETDATE())
                        ORDER BY Time DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);
                        cmd.Parameters.AddWithValue("@UserID", userId);

                        var records = new List<AttendanceRecord>();

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string locationText = "Office";
                                var locationJson = reader["Location"]?.ToString();

                                if (!string.IsNullOrEmpty(locationJson))
                                {
                                    try
                                    {
                                        var locData = JsonSerializer.Deserialize<LocationData>(locationJson);
                                        locationText = locData?.Address ?? "Office";
                                    }
                                    catch { }
                                }

                                string confidence = reader["Confidence"] != DBNull.Value ?
                                    $"{Math.Round(Convert.ToDouble(reader["Confidence"]) * 100, 1)}%" : "N/A";

                                // Get photo as base64 for display
                                string photoBase64 = null;
                                if (reader["Photo"] != DBNull.Value)
                                {
                                    byte[] photoBytes = (byte[])reader["Photo"];
                                    photoBase64 = $"data:image/jpeg;base64,{Convert.ToBase64String(photoBytes)}";
                                }

                                records.Add(new AttendanceRecord
                                {
                                    PunchID = reader["PunchID"].ToString(),
                                    Type = reader["Type"].ToString(),
                                    Time = reader["PunchTime"].ToString(),
                                    Location = locationText,
                                    Confidence = confidence,
                                    PhotoBase64 = photoBase64
                                });
                            }
                        }

                        return Json(new { success = true, data = records });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get today attendance error: {ex.Message}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ============ HELPER METHODS ============
        private PhotoByteData GetUserPhotoBinary(string userId, int companyId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = @"
                        SELECT FullName, UPhoto 
                        FROM Users 
                        WHERE UserID = @UserID 
                        AND CompanyID = @CompanyID";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                if (reader["UPhoto"] != DBNull.Value)
                                {
                                    byte[] photoBytes = (byte[])reader["UPhoto"];

                                    if (photoBytes != null && photoBytes.Length > 1000)
                                    {
                                        return new PhotoByteData
                                        {
                                            FullName = reader["FullName"]?.ToString(),
                                            PhotoBytes = photoBytes
                                        };
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetUserPhotoBinary error: {ex.Message}");
            }

            return null;
        }

        private UserDetails GetUserDetails(string userId, int companyId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT FullName, Department, Designation, 
                               Shift, InTime, OutTime, UPhoto
                        FROM Users 
                        WHERE UserID = @UserID 
                        AND CompanyID = @CompanyID";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string photoBase64 = null;
                                if (reader["UPhoto"] != DBNull.Value)
                                {
                                    byte[] photoBytes = (byte[])reader["UPhoto"];
                                    if (photoBytes != null && photoBytes.Length > 0)
                                    {
                                        photoBase64 = Convert.ToBase64String(photoBytes);
                                    }
                                }

                                return new UserDetails
                                {
                                    FullName = reader["FullName"]?.ToString(),
                                    Department = reader["Department"]?.ToString(),
                                    Designation = reader["Designation"]?.ToString(),
                                    Shift = reader["Shift"]?.ToString(),
                                    InTime = reader["InTime"]?.ToString(),
                                    OutTime = reader["OutTime"]?.ToString(),
                                    PhotoBase64 = photoBase64 != null ? $"data:image/jpeg;base64,{photoBase64}" : null
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetUserDetails error: {ex.Message}");
            }

            return null;
        }

        private int GetCompanyIdFromUser(string userId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "SELECT TOP 1 CompanyID FROM Users WHERE UserID = @UserID";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        var result = cmd.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : 1;
                    }
                }
            }
            catch
            {
                return 1;
            }
        }

        private byte[] CleanBase64ToBytes(string base64String)
        {
            try
            {
                if (string.IsNullOrEmpty(base64String))
                    return null;

                // Remove data URL prefix if present
                if (base64String.Contains("data:image"))
                {
                    int commaIndex = base64String.IndexOf(',');
                    if (commaIndex >= 0)
                    {
                        base64String = base64String.Substring(commaIndex + 1);
                    }
                }

                // Clean the string
                base64String = base64String.Trim()
                    .Replace(" ", "+")
                    .Replace("\r", "")
                    .Replace("\n", "")
                    .Replace("\t", "");

                // Add padding if needed
                int mod4 = base64String.Length % 4;
                if (mod4 > 0)
                {
                    base64String += new string('=', 4 - mod4);
                }

                return Convert.FromBase64String(base64String);
            }
            catch (Exception ex)
            {
                _logger.LogError($"CleanBase64ToBytes error: {ex.Message}");
                return null;
            }
        }

        private Image ByteArrayToImage(byte[] byteArray)
        {
            try
            {
                using var ms = new MemoryStream(byteArray);
                return Image.FromStream(ms);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"ByteArrayToImage error: {ex.Message}");
                // Create default blank image
                return new Bitmap(100, 100);
            }
        }

        private Image ResizeImage(Image image, int width, int height)
        {
            if (image == null) return null;

            try
            {
                var destImage = new Bitmap(width, height);

                using (var graphics = Graphics.FromImage(destImage))
                {
                    graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                    graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;

                    graphics.DrawImage(image, 0, 0, width, height);
                }

                return destImage;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"ResizeImage error: {ex.Message}");
                return image;
            }
        }


        public class FaceVerifyRequest
        {
            public List<string> Frames { get; set; }
        }

        public async Task<IActionResult> VerifyFace([FromBody] FaceVerifyRequest request)
        {
            var UserID = User.FindFirstValue(ClaimTypes.NameIdentifier);

            byte[] storedPhotoBytes = null;
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    "SELECT TOP 1 Image FROM Attachment WHERE UserID = @UserID AND OBJType = 'UPImage'",
                    connection);
                command.Parameters.AddWithValue("@UserID", UserID);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync() && !reader.IsDBNull(0))
                        storedPhotoBytes = (byte[])reader["Image"];
                }
            }
            if (storedPhotoBytes == null)
                return Ok(new { isMatch = false, message = "No profile photo on file for this user." });

            string storedPhotoBase64 = Convert.ToBase64String(storedPhotoBytes);

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Add("X-API-Key", "TECHNO@t2026");

            var requestBody = new
            {
                frames = request.Frames,
                storedImageBase64 = storedPhotoBase64,
                threshold = 0.5
            };

            var response = await httpClient.PostAsync(
                "http://127.0.0.1:5001/verify-liveness-and-face",
                new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json")
            );

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError($"Face service returned {response.StatusCode}");
                return Ok(new { isMatch = false, message = "Face verification service error." });
            }

            var resultJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<FaceVerifyResult>(resultJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return Ok(result);
        }
    }

    public class FaceVerifyResult
    {
        public bool IsMatch { get; set; }
        public double Distance { get; set; }
        public double Confidence { get; set; }
        public string Message { get; set; }
    }
    // ============ MODEL CLASSES ===========
    public class CompareFacesRequest
    {
        public int CompanyID { get; set; }
        public string UserID { get; set; }
        public string CapturedImage { get; set; }
        public string StoredImage { get; set; }
    }

    public class SaveAttendanceRequest
    {
        public int CompanyID { get; set; }
        public string UserID { get; set; }
        public string UserName { get; set; }
        public string Photo { get; set; }
        public string CapturedImage { get; set; }
        public string Location { get; set; }
        public string Type { get; set; }
        public string Coordinates { get; set; }
    }

    public class PhotoByteData
    {
        public string FullName { get; set; }
        public byte[] PhotoBytes { get; set; }
    }

    public class UserDetails
    {
        public string FullName { get; set; }
        public string Department { get; set; }
        public string Designation { get; set; }
        public string Shift { get; set; }
        public string InTime { get; set; }
        public string OutTime { get; set; }
        public string PhotoBase64 { get; set; }
    }

    public class LocationData
    {
        public string Address { get; set; }
        public string Coordinates { get; set; }
        public string Timestamp { get; set; }
        public string DeviceInfo { get; set; }
    }

    public class AttendanceRecord
    {
        public string PunchID { get; set; }
        public string Type { get; set; }
        public string Time { get; set; }
        public string Location { get; set; }
        public string Confidence { get; set; }
        public string PhotoBase64 { get; set; }
    }

}