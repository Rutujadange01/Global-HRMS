using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Newtonsoft.Json;
using System.Data;
using System.Data.SqlClient;
using System.Dynamic;
using System.Globalization;
using System.Security.Claims;
using TECHNOSYNCERP.Models;
using TECHNOSYNCERP.Models.TECHNOSYNCERP.Models;

namespace TECHNOSYNCERP.Controllers
{
    public class EmployeeController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmployeeController> _logger;
        private readonly IWebHostEnvironment _env;
        public EmployeeController(
            ILogger<EmployeeController> logger,
            IConfiguration configuration, IWebHostEnvironment env)
        {
            _configuration = configuration;
            _logger = logger;
            _env = env;

        }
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
        // ================= VIEW =================
        #region Views

        public class MenuAuthorizeAttribute : Attribute, IAsyncActionFilter
        {
            private readonly string _objType;

            public MenuAuthorizeAttribute(string objType)
            {
                _objType = objType;
            }

            public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
            {
                var configuration = context.HttpContext.RequestServices.GetService<IConfiguration>();
                int userId = Convert.ToInt32(context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier));

                using (SqlConnection con = new SqlConnection(configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();

                    using (SqlCommand cmd = new SqlCommand(@"
                SELECT COUNT(1)
                FROM Menu M
                INNER JOIN MenuAuth MA ON M.MenuID = MA.MenuID
                WHERE MA.UserID = @UserID 
                      AND MA.Auth = 'Y'
                      AND M.ObjType = @ObjType", con))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        cmd.Parameters.AddWithValue("@ObjType", _objType);

                        int count = (int)await cmd.ExecuteScalarAsync();

                        if (count == 0)
                        {
                            context.Result = new RedirectToActionResult("AccessDenied", "Home", null);
                            return;
                        }
                    }
                }

                await next();
            }
        }

        [MenuAuthorize("LR")]
        public IActionResult LeaveApplication()
        {
            return View();
        }

        [MenuAuthorize("EWR")]
        public IActionResult EmpWorkRequest()
        {
            return View();
        }

        [MenuAuthorize("SR")]
        public IActionResult ShiftRequest()
        {
            return View();
        }

        [MenuAuthorize("ELR")]
        public IActionResult LoanRequest()
        {
            return View();
        }

        [MenuAuthorize("EAD")]
        public IActionResult AssetDeployment()
        {
            return View();
        }

        [MenuAuthorize("SFP")]
        public IActionResult SelfPerformance()
        {
            return View();
        }

        [MenuAuthorize("NOT")]
        public IActionResult Notifications()
        {
            return View();
        }

        [MenuAuthorize("HT")]
        public async Task<IActionResult> HelpdeskTicket()
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");
            int loginUserId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            bool isAssignee = false;

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                await con.OpenAsync();

                string query = @"SELECT *  FROM Emp_Helpdesk_Ticket WHERE AssignedTo = @UserId";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@UserId", loginUserId);

                    var result = await cmd.ExecuteScalarAsync();
                    if (result != null)
                        isAssignee = true;
                }
            }

            ViewBag.ShowAssignButton = isAssignee;

            return View();
        }

        [MenuAuthorize("EC")]
        public async Task<IActionResult> ExpenseClaims()
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");

            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            string departmentName = "";


            using (SqlConnection con = new SqlConnection(connectionString))
            {
                await con.OpenAsync();

                // 1️⃣ Get Department Name
                string deptQuery = @"SELECT d.DepartmentName 
                      FROM Users u
                      INNER JOIN Master_DepartmentMaster d 
                      ON u.DepartmentID = d.DepartmentID
                      WHERE u.UserID = @UserID";

                using (SqlCommand cmd = new SqlCommand(deptQuery, con))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    var result = await cmd.ExecuteScalarAsync();
                    departmentName = result?.ToString();
                }

                // 2️⃣ Check if user exists in LinkedUserID



            }

            ViewBag.Department = departmentName;


            return View();
        }

        [MenuAuthorize("UD")]
        public async Task<IActionResult> UserDocuments()
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string userFullName = User.FindFirstValue(ClaimTypes.Name);
                ViewBag.UserFullName = userFullName;

                return View();
            }
        }
        #endregion
        #region Leave Application
        // ================= INSERT / UPDATE from Admin Side =================
        public async Task<IActionResult> CREATELEAVEAPP([FromBody] LeaveApplication data)
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");

            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            string userName = User.FindFirstValue(ClaimTypes.Name);

            bool isInsert = false;

            try
            {
                Genrate_Query generator = new Genrate_Query();
                string query;

                // ================= INSERT =================
                if (data.ID == 0)
                {
                    isInsert = true;

                    data.CreatedDate = DateTime.Now;
                    data.CreatedByUId = userId;
                    data.CreatedByUName = userName;

                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    // Handle ApprovedBy based on Status
                    if (data.Status == "A" || data.Status == "R")
                    {
                        // If ApprovedBy is null or empty, use current logged-in user
                        if (data.ApprovedBy == null || data.ApprovedBy == 0)
                        {
                            data.ApprovedBy = userId;
                        }
                    }
                    else
                    {
                        // For Pending status, ApprovedBy should be null
                        data.ApprovedBy = null;
                    }

                    query = generator.GenerateInsertQuery(
                        data,
                        "Leave_Application",
                        "ID"
                    );
                }
                // ================= UPDATE =================
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    // Handle ApprovedBy based on Status for UPDATE
                    if (data.Status == "A" || data.Status == "R")
                    {
                        // If ApprovedBy is null or empty, use current logged-in user
                        if (data.ApprovedBy == null || data.ApprovedBy == 0)
                        {
                            data.ApprovedBy = userId;
                        }
                    }
                    else
                    {
                        // For Pending status, set ApprovedBy to null
                        data.ApprovedBy = null;
                    }

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Leave_Application",
                        "ID",
                        data.ID.ToString(),
                        ""
                    );
                }

                await using SqlConnection con = new SqlConnection(connectionString);
                await con.OpenAsync();

                await using SqlCommand cmd = new SqlCommand(query, con);
                cmd.CommandTimeout = 300;

                await cmd.ExecuteNonQueryAsync();

                return Json(new
                {
                    success = true,
                    message = isInsert
                        ? "Leave saved successfully."
                        : "Leave updated successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("Duplicate leave record exists.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "INSERTLeaveApp failed");
                return StatusCode(500, ex.Message);
            }
        }
        public async Task<IActionResult> GETLEAVEAPP(string fromDate = null, string toDate = null)
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @"
        SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;

        SELECT LA.*, CM.CompanyName, US.FullName AS UserFullName, US1.Username AS ApprovedByName, LM.LeaveName
        FROM Leave_Application LA WITH (NOLOCK)
        LEFT JOIN CompanyMaster CM WITH (NOLOCK) ON LA.CompanyID = CM.CompanyID
        LEFT JOIN Users US WITH (NOLOCK) ON LA.UserID = US.UserID
        LEFT JOIN Users US1 WITH (NOLOCK) ON LA.ApprovedBy = US1.UserID
        LEFT JOIN Master_LeaveMaster LM WITH (NOLOCK) ON LA.LeaveID = LM.LeaveID
        WHERE
            (
                CM.CreatedByUId = @userId
                OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = CM.CreatedByUId AND CreatedUserID = @userId)
                OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = CM.CompanyID AND UserID = @userId)
                OR EXISTS (SELECT 1 FROM CompanyMaster WITH (NOLOCK) WHERE CompanyID = CM.CompanyID AND CreatedByUId = @userId)
            )
            AND (@fromDate IS NULL OR CAST(LA.CreatedDate AS DATE) >= @fromDate)
            AND (@toDate IS NULL OR CAST(LA.CreatedDate AS DATE) <= @toDate)
        ORDER BY LA.ID DESC
        OPTION (RECOMPILE);";

                var dataList = new List<Dictionary<string, object>>();
                await using SqlConnection con = new SqlConnection(connectionString);
                await using SqlCommand cmd = new SqlCommand(query, con);

                cmd.CommandTimeout = 30;
                cmd.Parameters.AddWithValue("@userId", userId);

                // Parse incoming yyyy-MM-dd strings from the date inputs; pass DBNull if empty/invalid
                cmd.Parameters.Add("@fromDate", SqlDbType.Date).Value =
                    DateTime.TryParse(fromDate, out var fd) ? (object)fd.Date : DBNull.Value;
                cmd.Parameters.Add("@toDate", SqlDbType.Date).Value =
                    DateTime.TryParse(toDate, out var td) ? (object)td.Date : DBNull.Value;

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
                            row[col] = dt.ToString("dd/MM/yyyy");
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
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                _logger.LogWarning(ex, "Timeout/Deadlock in GETLEAVEAPP for user {UserId}", userId);
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GETLEAVEAPP failed for user {UserId}", userId);
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }

        public async Task<IActionResult> GETLEAVEAPPBYID(int id)
        {
            try
            {
                string query = " SELECT l.*, c.CompanyName,u.FullName from Leave_Application l left join CompanyMaster c on l.CompanyID=c.CompanyID left join Users u on l.UserID=u.UserID where l.ID= @ID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@ID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DeleteLeave([FromBody] LeaveApplication data)
        {
            try
            {
                string query = "DELETE FROM Leave_Application WHERE ID = @ID";

                await using SqlConnection con =
                    new SqlConnection(_configuration.GetConnectionString("ErpConnection"));

                await using SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@ID", data.ID);

                await con.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                return Json(new
                {
                    success = true,
                    message = "Leave deleted successfully."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DeleteLeave failed");
                return StatusCode(500, ex.Message);
            }
        }
        #endregion
        #region Emp_WorkRequest
        public async Task<IActionResult> InsertOrUpdateWorkRequest([FromBody] WorkRequestModel data)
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

                    query = generator.GenerateInsertQuery(data, "Emp_WorkRequest", "ID");
                }
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Emp_WorkRequest",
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
                    Message = isInsert ? "Work Request saved successfully." : "Request updated successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("A work request with the same code or name already exists.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
        [HttpPost]
        public async Task<IActionResult> UPDATEWORKREQUESTSTATUS([FromBody] WorkRequestModel model)
        {
            try
            {
                if (model == null || model.ID <= 0)
                {
                    return Json(new { success = false, message = "Invalid request" });
                }

                string query = @"
            UPDATE Emp_WorkRequest
            SET 
                Status = @Status,
                Rejection_Reason = @Rejection_Reason,
                UpdatedByUId = @UpdatedByUId
            WHERE ID = @ID";

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@ID", model.ID);
                        cmd.Parameters.AddWithValue("@Status", model.Status ?? "C");
                        cmd.Parameters.AddWithValue("@Rejection_Reason", model.Rejection_Reason ?? "");
                        cmd.Parameters.AddWithValue("@UpdatedByUId", model.UpdatedByUId > 0 ? model.UpdatedByUId : 0);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "Work request updated successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> GetWorkRequests(string fromDate = null, string toDate = null)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

                // Base query
                string query = @"SELECT WR.*, US.FullName AS UserFullName, AP.FullName AS ApprovedByName,  
                CASE WHEN WR.Status = 'R' THEN RJ.FullName ELSE NULL END AS RejectedByName
                 FROM Emp_WorkRequest WR   
                 LEFT JOIN Users US ON WR.UserID = US.UserID
                 LEFT JOIN Users AP ON WR.Approved_By = AP.UserID
                 LEFT JOIN Users RJ ON WR.UpdatedByUId = RJ.UserID 
                 WHERE WR.UserID = @userId";

                // Declare date variables once
                DateTime? fromDateParsed = null;
                DateTime? toDateParsed = null;

                // Parse fromDate
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParse(fromDate, out DateTime parsedFrom))
                    {
                        fromDateParsed = parsedFrom;
                        query += " AND WR.CreatedDate >= @FromDate";
                    }
                }

                // Parse toDate
                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParse(toDate, out DateTime parsedTo))
                    {
                        toDateParsed = parsedTo;
                        query += " AND WR.CreatedDate <= @ToDate";
                    }
                }

                // Add ORDER BY at the end
                query += " ORDER BY WR.ID DESC";

                var dataList = new List<Dictionary<string, object>>();

                await using SqlConnection con = new SqlConnection(connectionString);
                await using SqlCommand cmd = new SqlCommand(query, con);

                // Add userId parameter
                cmd.Parameters.AddWithValue("@userId", userId);

                // Add date parameters if they are valid
                if (fromDateParsed.HasValue)
                {
                    cmd.Parameters.AddWithValue("@FromDate", fromDateParsed.Value);
                }

                if (toDateParsed.HasValue)
                {
                    // Add one day to include the entire end date
                    cmd.Parameters.AddWithValue("@ToDate", toDateParsed.Value.AddDays(1));
                }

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
                            // Format datetime values properly
                            if (dt.TimeOfDay == TimeSpan.Zero)
                            {
                                row[col] = dt.ToString("dd/MM/yyyy");
                            }
                            else
                            {
                                row[col] = dt.ToString("dd/MM/yyyy HH:mm:ss");
                            }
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
                _logger.LogError(ex, "GetWorkRequests failed");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        // ================= DELETE =================
        public async Task<IActionResult> DeleteWorkRequest(int id)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                string query = "DELETE FROM Emp_WorkRequest WHERE ID = @ID";

                await using SqlConnection con = new SqlConnection(connectionString);
                await using SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@ID", id);

                await con.OpenAsync();
                int rows = await cmd.ExecuteNonQueryAsync();

                if (rows == 0)
                {
                    return Json(new { success = false, message = "Record not found" });
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DeleteWorkRequest failed");
                return StatusCode(500, ex.Message);
            }
        }

        #endregion
        #region Asset Deployment Methods
        [HttpGet]
        public async Task<IActionResult> GETASSETDEPLOYMENTS(string fromDate = null, string toDate = null)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                string userRole = User.FindFirstValue(ClaimTypes.Role); // Get user role

                string query;

                // Check if user has RoleA (Admin)
                if (userRole == "A") // Replace "A" with your actual role name
                {
                    query = @"SELECT  p.*,  u.FullName, A.AssetCode
                     FROM Master_AssetDeployment p
                     LEFT JOIN Users u ON p.UserID = u.UserID
                     LEFT JOIN Master_Asset A ON p.AssetID = A.AssetID"; // Get all data for Admin
                }
                else
                {
                    // Base query for non-admin users
                    query = @"SELECT  p.*, u.FullName, A.AssetCode
                     FROM Master_AssetDeployment p
                     LEFT JOIN Users u ON p.UserID = u.UserID
                     LEFT JOIN Master_Asset A ON p.AssetID = A.AssetID
                     WHERE p.UserID = @userId
                       AND p.Status = 'A'";

                    // Add CreatedDate filter conditions for non-admin users only
                    if (!string.IsNullOrEmpty(fromDate))
                    {
                        if (DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                        {
                            query += " AND p.CreatedDate >= @FromDate";
                        }
                    }

                    if (!string.IsNullOrEmpty(toDate))
                    {
                        if (DateTime.TryParse(toDate, out DateTime toDateParsed))
                        {
                            // Add one day to include the entire end date
                            query += " AND p.CreatedDate <= @ToDate";
                        }
                    }
                }

                // Add ORDER BY at the end
                query += " ORDER BY p.CreatedDate DESC";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                // Add parameters based on user role
                if (userRole != "A")
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);

                    // Add date parameters for non-admin users if they are valid
                    if (!string.IsNullOrEmpty(fromDate) && DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                    {
                        cmd.Parameters.AddWithValue("@FromDate", fromDateParsed);
                    }

                    if (!string.IsNullOrEmpty(toDate) && DateTime.TryParse(toDate, out DateTime toDateParsed))
                    {
                        // Add one day to include the entire end date
                        cmd.Parameters.AddWithValue("@ToDate", toDateParsed.AddDays(1));
                    }
                }

                cmd.CommandTimeout = 300;

                await con.OpenAsync();
                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> GETAssetForApproved()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");


                string query = @"
                SELECT  p.*, u.FullName, A.AssetCode
        FROM Master_AssetDeployment p
        LEFT JOIN Users u ON p.UserID = u.UserID
        LEFT JOIN Master_Asset A ON p.AssetID = A.AssetID
        WHERE p.DeploymentStatus = 'Deployed'
          AND p.Status = 'P'; ";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                ;
                cmd.CommandTimeout = 300;

                await con.OpenAsync();

                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        public async Task<IActionResult> GETUSERASSET(string userId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                string query = @"SELECT * 
                     FROM Master_AssetDeployment 
                     WHERE UserID = @userId AND Status = 'A'or Status='R'";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                // ✅ Add this line (missing in your code)
                cmd.Parameters.AddWithValue("@userId", userId);

                cmd.CommandTimeout = 300;

                await con.OpenAsync();
                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        public async Task<IActionResult> UPDATEASSETDEPLOYMENT([FromBody] AssetDeployment data)
        {

            string connectionString = _configuration.GetConnectionString("ErpConnection");
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name);

            bool isInsert = false;

            try
            {
                Genrate_Query generator = new Genrate_Query();
                string query;

                if (data.DeploymentID == 0)
                {
                    isInsert = true;

                    data.CreatedDate = DateTime.Now;
                    data.CreatedByUId = userId;
                    data.CreatedByUName = userName;
                    data.UpdatedDate = DateTime.Now;
                    data.DeploymentDate = DateTime.Now;
                    data.DeployedByUserID = userId;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;
                    data.DeploymentID = 0;

                    query = generator.GenerateInsertQuery(data, "Master_AssetDeployment", "DeploymentID");
                }
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Master_AssetDeployment",
                        "DeploymentID",
                        data.DeploymentID.ToString(),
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
                    Message = isInsert ? "Deployment saved successfully." : "Deployment updated successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("A ticket with the same code or name already exists.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
        [HttpPost]

        public async Task<IActionResult> APPROVEASSETDEPLOYMENT([FromBody] StatusUpdateModel data)
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name);

            try
            {
                string query = @"
                            UPDATE Master_AssetDeployment 
                            SET Status = @Status, 
                                ApprovedByID = @ApprovedByID,
                                ApprovalDate = @ApprovalDate,
                                UpdatedDate = @UpdatedDate,
                                UpdatedByUId = @UpdatedByUId,
                                UpdatedByUName = @UpdatedByUName
                            WHERE DeploymentID = @DeploymentID";

                await using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    await using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@Status", data.Status);

                        cmd.Parameters.AddWithValue("@ApprovedByID", userId);
                        cmd.Parameters.AddWithValue("@ApprovalDate", DateTime.Now);
                        cmd.Parameters.AddWithValue("@UpdatedDate", DateTime.Now);
                        cmd.Parameters.AddWithValue("@UpdatedByUId", userId);
                        cmd.Parameters.AddWithValue("@UpdatedByUName", userName);
                        cmd.Parameters.AddWithValue("@DeploymentID", data.DeploymentID);
                        cmd.CommandTimeout = 300;

                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            return NotFound(new { success = false, message = "Deployment not found" });
                        }
                    }
                }

                return Json(new
                {
                    success = true,
                    message = "Status updated successfully."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        #endregion
        #region Shift Roaster Methods

        public async Task<IActionResult> GETSHIFT()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                // Get UserID from Claims
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

                // Current Date Details
                DateTime today = DateTime.Now;
                int currentMonth = today.Month;
                int currentYear = today.Year;
                int currentWeek = ((today.Day - 1) / 7) + 1;

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    using (SqlCommand cmd = new SqlCommand("usp_GetEmployeeCurrentShift", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        cmd.Parameters.AddWithValue("@RosterMonth", currentMonth);
                        cmd.Parameters.AddWithValue("@RosterYear", currentYear);
                        cmd.Parameters.AddWithValue("@WeekNumber", currentWeek);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            var result = new List<ExpandoObject>();

                            while (await reader.ReadAsync())
                            {
                                var row = new ExpandoObject() as IDictionary<string, object>;

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    string columnName = reader.GetName(i);
                                    object value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                    row[columnName] = value;
                                }

                                result.Add((ExpandoObject)row);
                            }

                            return Ok(new
                            {
                                Success = true,
                                Message = result.Any() ? "Data retrieved successfully" : "No data found",
                                Data = result,
                                Metadata = new
                                {
                                    UserId = userId,
                                    Month = currentMonth,
                                    Year = currentYear,
                                    Week = currentWeek,
                                    RecordCount = result.Count
                                }
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETSHIFTROASTER()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                int companyId = Convert.ToInt32(User.FindFirstValue("CompanyID"));

                string query = @"
                            SELECT  u.UserID, u.FullName, s.ShiftID,s.ShiftName,s.StartTime,s.EndTime
                            FROM Users u
                            CROSS APPLY STRING_SPLIT(u.ShiftID, ',') ss
                            LEFT JOIN Master_ShiftMaster s  ON s.ShiftID = TRY_CAST(ss.value AS INT)
                            WHERE u.UserID = @userId  AND u.IsActive = 1; ";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@CompanyId", companyId);
                cmd.CommandTimeout = 300;

                await con.OpenAsync();

                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        #endregion
        #region Self Performance Methods
        public async Task<IActionResult> GETHSELFPERFORMANCE(string fromDate = null, string toDate = null)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                int companyId = Convert.ToInt32(User.FindFirstValue("CompanyID"));

                // Base query
                string query = @"SELECT  s.*, u1.FullName AS AssessedBy,  
                 u2.FullName AS FullName,
                 C.CompanyName AS Company,
                 fy.FYCode
                 FROM Master_ESkillPerformance s
                 LEFT JOIN Users u1 ON s.AssessedByUserID = u1.UserID
                 LEFT JOIN Users u2 ON s.UserID = u2.UserID
                 LEFT JOIN CompanyMaster C ON s.CompanyID = C.CompanyID
                 LEFT JOIN Master_FinYear fy ON fy.FYID = s.ReviewPeriod
                 WHERE s.UserID = @UserId";

                // Declare date variables once
                DateTime? fromDateParsed = null;
                DateTime? toDateParsed = null;

                // Parse fromDate
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParse(fromDate, out DateTime parsedFrom))
                    {
                        fromDateParsed = parsedFrom;
                        query += " AND s.CreatedDate >= @FromDate";
                    }
                }

                // Parse toDate
                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParse(toDate, out DateTime parsedTo))
                    {
                        toDateParsed = parsedTo;
                        query += " AND s.CreatedDate <= @ToDate";
                    }
                }

                // Add ORDER BY at the end
                query += " ORDER BY s.SkillPID DESC";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                // Add required parameters
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@CompanyId", companyId);

                // Add date parameters if they are valid
                if (fromDateParsed.HasValue)
                {
                    cmd.Parameters.AddWithValue("@FromDate", fromDateParsed.Value);
                }

                if (toDateParsed.HasValue)
                {
                    // Add one day to include the entire end date
                    cmd.Parameters.AddWithValue("@ToDate", toDateParsed.Value.AddDays(1));
                }

                cmd.CommandTimeout = 300;

                await con.OpenAsync();
                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> INSERTSELFPERFORMANCE([FromBody] SelfPerformance data)
        {

            string connectionString = _configuration.GetConnectionString("ErpConnection");
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name);
            int companyId = Convert.ToInt32(User.FindFirstValue("CompanyID"));
            bool isInsert = false;

            try
            {
                Genrate_Query generator = new Genrate_Query();
                string query;

                if (data.SkillPID == 0)
                {
                    isInsert = true;

                    data.CreatedDate = DateTime.Now;
                    data.CreatedByUId = userId;
                    data.CreatedByUName = userName;
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;
                    data.CompanyID = companyId;
                    data.SkillPID = 0;

                    query = generator.GenerateInsertQuery(data, "Master_ESkillPerformance", "SkillPID");
                }
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Master_ESkillPerformance",
                        "SkillPID",
                        data.SkillPID.ToString(),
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
                    Message = isInsert ? "skill saved successfully." : "skill updated successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("A ticket with the same code or name already exists.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        public async Task<IActionResult> DELETESELFPERFORMANCE(int id)
        {
            try
            {
                string query = "DELETE FROM Master_ESkillPerformance WHERE SkillPID = @SkillPID";

                await using var con = new SqlConnection(
                    _configuration.GetConnectionString("ErpConnection"));

                await using var cmd = new SqlCommand(query, con);

                cmd.Parameters.Add("@SkillPID", SqlDbType.Int).Value = id;

                await con.OpenAsync();

                int rows = await cmd.ExecuteNonQueryAsync();

                if (rows == 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "claim not found."
                    });
                }

                return Json(new
                {
                    success = true,
                    message = "claim deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        public async Task<IActionResult> GetQuartersByYear(string year)
        {
            try
            {
                if (string.IsNullOrEmpty(year))
                    return BadRequest(new { error = "Year is required" });

                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                int companyId = Convert.ToInt32(User.FindFirstValue("CompanyID"));

                string query = @"
                                SELECT FYID, FYCode 
                                FROM Master_FinYear 
                                WHERE [Year] = @year";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                // Add the year parameter
                if (int.TryParse(year, out int yearInt))
                    cmd.Parameters.AddWithValue("@year", yearInt);
                else
                    cmd.Parameters.AddWithValue("@year", year);
                cmd.CommandTimeout = 300;

                await con.OpenAsync();
                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        public IActionResult GetReviewYears()
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");
            var list = new List<object>();

            try
            {
                using SqlConnection con = new SqlConnection(connectionString);
                string sql = @"
                             SELECT DISTINCT [Year] 
                             FROM Master_FinYear 
                             WHERE [Year] IS NOT NULL 
                             ORDER BY [Year] DESC";

                using SqlCommand cmd = new SqlCommand(sql, con);
                con.Open();

                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var yearValue = reader["Year"]?.ToString();
                    if (!string.IsNullOrEmpty(yearValue))
                    {
                        list.Add(new { Year = yearValue });
                    }
                }

                return Json(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message, details = ex.ToString() });
            }
        }


        #endregion
        #region Helpdesk Ticket Methods

        [HttpPost]
        public async Task<IActionResult> INSERTHELPDESKTICKET([FromBody] HelpdeskTicket data)
        {

            string connectionString = _configuration.GetConnectionString("ErpConnection");
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name);

            bool isInsert = false;

            try
            {
                Genrate_Query generator = new Genrate_Query();
                string query;

                if (data.TicketID == 0)
                {
                    isInsert = true;

                    data.CreatedDate = DateTime.Now;
                    data.CreatedByUId = userId;
                    data.CreatedByUName = userName;
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;
                    data.TicketID = 0;

                    query = generator.GenerateInsertQuery(data, "Emp_Helpdesk_Ticket", "TicketID");
                }
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Emp_Helpdesk_Ticket",
                        "TicketID",
                        data.TicketID.ToString(),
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
                    Message = isInsert ? "Ticket saved successfully." : "Ticket updated successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("A ticket with the same code or name already exists.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
        public async Task<IActionResult> GETHELPDESKTICKETSFEdit(int id)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                string query = @"SELECT  EHT.*, 
                         U.FullName  AS TicketUserName,
                         AU.FullName AS AssignedName,
                         RU.FullName AS ResolvedByName,
                         CU.FullName AS ClosedByName,
                         AP.FullName AS ApprovedByName
                         FROM Emp_Helpdesk_Ticket EHT
                         LEFT JOIN [Users] U   ON EHT.UserID     = U.UserID
                         LEFT JOIN [Users] AU  ON EHT.AssignedTo = AU.UserID
                         LEFT JOIN [Users] RU  ON EHT.ResolvedBy = RU.UserID
                         LEFT JOIN [Users] CU  ON EHT.ClosedBy   = CU.UserID
                         LEFT JOIN [Users] AP  ON EHT.ApprovedBy = AP.UserID
                         WHERE TicketID=@id;";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@id", id);
                cmd.CommandTimeout = 300;

                await con.OpenAsync();

                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        [HttpGet]
        [Route("Employee/GETHELPDESKTICKETS")]
        public async Task<IActionResult> GETHELPDESKTICKETS(string fromDate = null, string toDate = null)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                int companyId = Convert.ToInt32(User.FindFirstValue("CompanyID"));

                // Base query
                string query = @"SELECT  EHT.*, 
          U.FullName  AS TicketUserName,
          AU.FullName AS AssignedName,
          RU.FullName AS ResolvedByName,
          CU.FullName AS ClosedByName,
          AP.FullName AS ApprovedByName
          FROM Emp_Helpdesk_Ticket EHT
          LEFT JOIN Users U   ON EHT.UserID     = U.UserID
          LEFT JOIN Users AU  ON EHT.AssignedTo = AU.UserID
          LEFT JOIN Users RU  ON EHT.ResolvedBy = RU.UserID
          LEFT JOIN Users CU  ON EHT.ClosedBy   = CU.UserID
          LEFT JOIN Users AP  ON EHT.ApprovedBy = AP.UserID
          WHERE EHT.UserID = @userId 
          AND   EHT.CompanyID = @companyId";

                // Declare date variables once
                DateTime? fromDateParsed = null;
                DateTime? toDateParsed = null;

                // Parse fromDate
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParse(fromDate, out DateTime parsedFrom))
                    {
                        fromDateParsed = parsedFrom;
                        query += " AND EHT.CreatedDate >= @FromDate";
                    }
                }

                // Parse toDate
                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParse(toDate, out DateTime parsedTo))
                    {
                        toDateParsed = parsedTo;
                        query += " AND EHT.CreatedDate <= @ToDate";
                    }
                }

                // Add ORDER BY at the end
                query += " ORDER BY EHT.CreatedDate DESC";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                // Add required parameters
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@CompanyId", companyId);

                // Add date parameters if they are valid
                if (fromDateParsed.HasValue)
                {
                    cmd.Parameters.AddWithValue("@FromDate", fromDateParsed.Value);
                }

                if (toDateParsed.HasValue)
                {
                    // Add one day to include the entire end date
                    cmd.Parameters.AddWithValue("@ToDate", toDateParsed.Value.AddDays(1));
                }

                cmd.CommandTimeout = 300;

                await con.OpenAsync();

                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> GETRESOLVEDTICKETS()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));


                string query = @"SELECT  EHT.*, 
             U.FullName  AS TicketUserName,
             AU.FullName AS AssignedName,
             RU.FullName AS ResolvedByName,
             CU.FullName AS ClosedByName,
             AP.FullName AS ApprovedByName
             FROM Emp_Helpdesk_Ticket EHT
             LEFT JOIN [Users] U   ON EHT.UserID     = U.UserID
             LEFT JOIN [Users] AU  ON EHT.AssignedTo = AU.UserID
             LEFT JOIN [Users] RU  ON EHT.ResolvedBy = RU.UserID
             LEFT JOIN [Users] CU  ON EHT.ClosedBy   = CU.UserID
             LEFT JOIN [Users] AP  ON EHT.ApprovedBy = AP.UserID
             WHERE EHT.AssignedTo = @userId

             AND   EHT.Status = 'A' OR EHT.Status = 'RO'
             ORDER BY EHT.CreatedDate DESC;";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@UserId", userId);

                cmd.CommandTimeout = 300;

                await con.OpenAsync();

                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        public async Task<IActionResult> GETHELPDESKTICKETSNUMBER()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int UserID = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                int CompanyID = Convert.ToInt32(User.FindFirstValue("CompanyID"));

                string query = @"  SELECT ISNULL(MAX(TicketNumber), 0) + 1 AS NextTicketNumber
                         FROM [Emp_Helpdesk_Ticket]
                         WHERE CompanyID = @CompanyID
                         AND UserID = @UserID;";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@UserId", UserID);
                cmd.Parameters.AddWithValue("@CompanyId", CompanyID);
                cmd.CommandTimeout = 300;

                await con.OpenAsync();

                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        public async Task<IActionResult> DELETEHELPDESKTICKETS(int id)
        {
            try
            {
                string query = "DELETE FROM Emp_Helpdesk_Ticket WHERE TicketID = @TicketID";

                await using var con = new SqlConnection(
                    _configuration.GetConnectionString("ErpConnection"));

                await using var cmd = new SqlCommand(query, con);

                cmd.Parameters.Add("@TicketID", SqlDbType.Int).Value = id;

                await con.OpenAsync();

                int rows = await cmd.ExecuteNonQueryAsync();

                if (rows == 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "claim not found."
                    });
                }

                return Json(new
                {
                    success = true,
                    message = "claim deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        #endregion
        #region Expense Claims Methods

        [HttpPost]
        public async Task<IActionResult> INSERTEXPENSECLAIMSWITHATTACHMENTS([FromBody] EClaimsWithAttachmentsPayload payload)
        {
            if (payload?.FormData == null)
            {
                return Json(new { success = false, message = "Invalid payload - missing form data" });
            }

            string connectionString = _configuration.GetConnectionString("ErpConnection");
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var CompanyID = Convert.ToInt32(User.FindFirstValue("CompanyID"));
            var userName = User.FindFirstValue(ClaimTypes.Name) ?? "";

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                await con.OpenAsync();
                using (SqlTransaction transaction = con.BeginTransaction())
                {
                    try
                    {
                        int generatedClaimId;
                        var expenseClaim = payload.FormData;
                        Genrate_Query generator = new Genrate_Query();
                        bool isInsert = (expenseClaim.ID == null || expenseClaim.ID == 0);

                        // ==================== 1. Handle Expense Claim (INSERT or UPDATE) ====================
                        if (isInsert)
                        {
                            // Set audit fields for insert
                            expenseClaim.CreatedDate = DateTime.Now;
                            expenseClaim.CreatedByUId = userId;
                            expenseClaim.UserID = userId;
                            expenseClaim.CreatedByUName = userName;
                            expenseClaim.UpdatedDate = DateTime.Now;
                            expenseClaim.UpdatedByUId = userId;
                            expenseClaim.CompanyID = CompanyID;
                            expenseClaim.UpdatedByUName = userName;
                            expenseClaim.ID = 0;

                            string insertClaimQuery = generator.GenerateInsertQuery(
                                expenseClaim,
                                "Emp_ExpenseClaims",
                                "ID"
                            );

                            using (SqlCommand cmd = new SqlCommand(
                                insertClaimQuery + "; SELECT SCOPE_IDENTITY();", con, transaction))
                            {
                                generatedClaimId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                            }
                        }
                        else
                        {
                            // Set audit fields for update
                            expenseClaim.UpdatedDate = DateTime.Now;
                            expenseClaim.UpdatedByUId = userId;
                            expenseClaim.CompanyID = CompanyID;
                            expenseClaim.UserID = userId;
                            expenseClaim.UpdatedByUName = userName;

                            string updateClaimQuery = generator.GenerateUpdateQuery(
                                expenseClaim,
                                "Emp_ExpenseClaims",
                                "ID",
                                expenseClaim.ID.ToString(),
                                ""
                            );

                            using (SqlCommand cmd = new SqlCommand(updateClaimQuery, con, transaction))
                            {
                                await cmd.ExecuteNonQueryAsync();
                            }

                            generatedClaimId = expenseClaim.ID.Value;
                        }

                        // ==================== 2. Handle Attachments - Multiple Records ====================
                        // First, optionally delete existing attachments if this is an update
                        if (!isInsert)
                        {
                            string deleteAttachmentsQuery = "DELETE FROM Attachment WHERE DocEntry = @DocEntry AND OBJType = 'EXC'";
                            using (SqlCommand cmd = new SqlCommand(deleteAttachmentsQuery, con, transaction))
                            {
                                cmd.Parameters.Add("@DocEntry", SqlDbType.Int).Value = generatedClaimId;
                                cmd.Parameters.Add("@OBJType", SqlDbType.VarChar, 50).Value = "EXC";
                                await cmd.ExecuteNonQueryAsync();
                            }
                        }

                        // Insert new attachments - MULTIPLE ENTRIES (one per file)
                        if (payload.Attachments != null && payload.Attachments.Any())
                        {
                            int attachmentCount = 0;
                            foreach (var attachment in payload.Attachments)
                            {
                                // Convert base64 string to byte array for Image
                                byte[] imageBytes = null;
                                if (!string.IsNullOrEmpty(attachment.Image))
                                {
                                    string base64 = attachment.Image.Contains("base64,")
                                        ? attachment.Image.Split("base64,")[1]
                                        : attachment.Image;
                                    imageBytes = Convert.FromBase64String(base64);
                                }

                                // Insert each attachment as a separate record
                                string insertAttachmentQuery = @"
                                     INSERT INTO Attachment
                                     (DocEntry, UserID, CompanyID, OBJType, Image, 
                                      CreatedDate, CreatedByUId, CreatedByUName,
                                      UpdatedDate, UpdatedByUId, UpdatedByUName)
                                     VALUES
                                     (@DocEntry, @UserID, @CompanyID, @OBJType, @Image,
                                      @CreatedDate, @CreatedByUId, @CreatedByUName,
                                      @UpdatedDate, @UpdatedByUId, @UpdatedByUName)";

                                using (SqlCommand cmd = new SqlCommand(insertAttachmentQuery, con, transaction))
                                {
                                    cmd.Parameters.Add("@DocEntry", SqlDbType.Int).Value = generatedClaimId;
                                    cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                                    cmd.Parameters.Add("@CompanyID", SqlDbType.Int).Value = CompanyID;
                                    cmd.Parameters.Add("@OBJType", SqlDbType.VarChar, 50).Value = "EXC"; // Expense Claim object type
                                    cmd.Parameters.Add("@Image", SqlDbType.VarBinary, -1).Value = imageBytes ?? (object)DBNull.Value;

                                    cmd.Parameters.Add("@CreatedDate", SqlDbType.DateTime).Value = DateTime.Now;
                                    cmd.Parameters.Add("@CreatedByUId", SqlDbType.VarChar, 50).Value = userId.ToString();
                                    cmd.Parameters.Add("@CreatedByUName", SqlDbType.VarChar, 100).Value = userName;

                                    cmd.Parameters.Add("@UpdatedDate", SqlDbType.DateTime).Value = DateTime.Now;
                                    cmd.Parameters.Add("@UpdatedByUId", SqlDbType.VarChar, 50).Value = userId.ToString();
                                    cmd.Parameters.Add("@UpdatedByUName", SqlDbType.VarChar, 100).Value = userName;

                                    await cmd.ExecuteNonQueryAsync();
                                    attachmentCount++;
                                }
                            }
                        }

                        // ==================== 3. Commit Transaction ====================
                        transaction.Commit();

                        return Json(new
                        {
                            success = true,
                            message = isInsert
                                ? $"Expense claim saved successfully with {payload.Attachments?.Count ?? 0} attachment(s)"
                                : $"Expense claim updated successfully with {payload.Attachments?.Count ?? 0} attachment(s)",
                            ClaimID = generatedClaimId,
                            AttachmentCount = payload.Attachments?.Count ?? 0
                        });
                    }
                    catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
                    {
                        transaction.Rollback();
                        return Json(new
                        {
                            success = false,
                            message = "A duplicate record exists.",
                            error = ex.Message
                        });
                    }
                    catch (FormatException ex) when (ex.Message.Contains("Base64"))
                    {
                        transaction.Rollback();
                        return Json(new
                        {
                            success = false,
                            message = "Invalid image format. Please check the attachment(s).",
                            error = ex.Message
                        });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return Json(new
                        {
                            success = false,
                            message = "Error saving expense claim and attachments",
                            error = ex.Message,
                            stackTrace = ex.StackTrace
                        });
                    }
                }
            }
        }
        [HttpPost]
        public async Task<IActionResult> UpdateStatus([FromBody] ExpenseClaims request)
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");

            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name) ?? "";

            string query = @"
                     UPDATE Emp_ExpenseClaims 
                     SET Status = @Status,
                         Rejection_Reason = @Reason,
                         UpdatedDate = @UpdatedDate,
                         UpdatedByUId = @UserId,
                         UpdatedByUName = @UserName
                     WHERE ID = @ID";

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                await con.OpenAsync();
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@ID", request.ID);
                    cmd.Parameters.AddWithValue("@Status", request.Status);
                    cmd.Parameters.AddWithValue("@Reason", (object?)request.Rejection_Reason ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@UpdatedDate", DateTime.Now);
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.Parameters.AddWithValue("@UserName", userName);

                    await cmd.ExecuteNonQueryAsync();
                }
            }

            return Json(new { success = true, message = "Status updated successfully" });
        }
        public async Task<IActionResult> UpdatePaymentStatus([FromBody] ExpenseClaims request)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var userName = User.FindFirstValue(ClaimTypes.Name) ?? "";

                string query = @"
                                 UPDATE Emp_ExpenseClaims 
                                 SET Payment_Status = @Payment_Status,
                                     Rejection_Reason = @Reason,
                                     Processed_Date = @Processed_Date,
                                     Processed_By = @UserId
                                 WHERE ID = @ID";

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@ID", request.ID);
                        cmd.Parameters.AddWithValue("@Payment_Status", request.Payment_Status); // Fixed: Added Payment_Status parameter
                        cmd.Parameters.AddWithValue("@Reason", string.IsNullOrEmpty(request.Rejection_Reason) ? DBNull.Value : (object)request.Rejection_Reason);
                        cmd.Parameters.AddWithValue("@Processed_Date", DateTime.Now);
                        cmd.Parameters.AddWithValue("@UserId", userId);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "Payment status updated successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> GETEXPENSECLAIMS(string fromDate = null, string toDate = null)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var CompanyID = Convert.ToInt32(User.FindFirstValue("CompanyID"));

                // Call stored procedure with date parameters
                string query = @"EXEC SP_GetExpenseWithAttachments @UserId = @userId, @CompanyID = @CompanyID, @FromDate = @FromDate, @ToDate = @ToDate";

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                // Add required parameters
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@CompanyID", CompanyID);

                // Add date parameters (handle null values)
                if (!string.IsNullOrEmpty(fromDate) && DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                {
                    cmd.Parameters.AddWithValue("@FromDate", fromDateParsed);
                }
                else
                {
                    cmd.Parameters.AddWithValue("@FromDate", DBNull.Value);
                }

                if (!string.IsNullOrEmpty(toDate) && DateTime.TryParse(toDate, out DateTime toDateParsed))
                {
                    cmd.Parameters.AddWithValue("@ToDate", toDateParsed);
                }
                else
                {
                    cmd.Parameters.AddWithValue("@ToDate", DBNull.Value);
                }

                cmd.CommandTimeout = 300;

                await con.OpenAsync();

                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

                        // Format DateTime values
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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> GETPAYMENTAPPROVAL(string Department)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                int companyId = Convert.ToInt32(User.FindFirstValue("CompanyID"));

                string query = "";

                // ✅ Condition based on Department
                if (!string.IsNullOrEmpty(Department) &&
               (Department.Equals("Account", StringComparison.OrdinalIgnoreCase) ||
                Department.Equals("Accounts", StringComparison.OrdinalIgnoreCase) ||
                Department.Equals("Acoounts", StringComparison.OrdinalIgnoreCase)))
                {
                    query = @"SELECT EC.*, U.FullName AS EmployeeName, C.CompanyName, U2.FullName as ApprovedByName
                      FROM Emp_ExpenseClaims EC
                      LEFT JOIN Users U ON EC.UserID = U.UserID
                      LEFT JOIN Users U2 ON EC.Approved_By = U2.UserID
                      LEFT JOIN CompanyMaster C ON U.CompanyID = C.CompanyID
                      WHERE EC.Status = 'A'";
                }
                else
                {
                    query = @"SELECT EC.*, U.FullName AS EmployeeName, C.CompanyName, U2.FullName as ApprovedByName
                      FROM Master_EmpReportingTo MRT
                      INNER JOIN Emp_ExpenseClaims EC ON MRT.UserID = EC.UserID
                      LEFT JOIN Users U ON EC.UserID = U.UserID
                      LEFT JOIN Users U2 ON EC.Approved_By = U2.UserID
                      LEFT JOIN CompanyMaster C ON U.CompanyID = C.CompanyID
                      WHERE MRT.LinkedUserID = @UserId AND EC.Status = 'A'";
                }

                var dataList = new List<Dictionary<string, object>>();

                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);

                // ✅ Add parameter only when needed
                if (Department != "Account")
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);
                }

                cmd.CommandTimeout = 300;

                await con.OpenAsync();
                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        string columnName = rdr.GetName(i);
                        object value = rdr.IsDBNull(i) ? null : rdr.GetValue(i);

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

                return Ok(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        public async Task<IActionResult> DELETECLAIMS(int id)
        {
            try
            {
                string query = "DELETE FROM Attachment WHERE DocEntry = @ID AND OBJType = 'EXC'; " +
                    "DELETE FROM Emp_ExpenseClaims WHERE ID = @ID;";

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
                        message = "claim not found."
                    });
                }

                return Json(new
                {
                    success = true,
                    message = "claim deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        #endregion
        #region Shift Request Methods
        [HttpPost]
        public async Task<IActionResult> INSERTSHIFTREQUEST([FromBody] ShiftRequest data)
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

                    query = generator.GenerateInsertQuery(data, "Emp_ShiftRequests", "ID");
                }
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Emp_ShiftRequests",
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
        [HttpPost]
        public async Task<IActionResult> UPDATECANCELLATION([FromBody] ShiftRequest model)
        {
            try
            {
                if (model == null || model.ID <= 0)
                {
                    return Json(new { success = false, message = "Invalid request" });
                }

                string query = @"
                    UPDATE Emp_ShiftRequests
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
                        cmd.Parameters.AddWithValue("@Rejection_Reason", model.Rejection_Reason ?? "");

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "Shift request cancelled successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public async Task<IActionResult> GETSHIFTREQUESTS(string fromDate = null, string toDate = null)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

                // Base query
                string query = @"SELECT E.*, S.ShiftName AS CurrentShift,  
                        U.FullName AS UserName, 
                        AU.FullName AS ApprovedByName 
                    FROM Emp_ShiftRequests E
                    LEFT JOIN Master_ShiftMaster S 
                        ON E.Current_ShiftID = S.ShiftID
                    LEFT JOIN Users U 
                        ON E.UserID = U.UserID
                    LEFT JOIN Users AU 
                        ON E.Approved_By = AU.UserID
                    WHERE E.UserID = @UserId";

                // Add CreatedDate filter conditions
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                    {
                        query += " AND E.CreatedDate >= @FromDate";
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParse(toDate, out DateTime toDateParsed))
                    {
                        // Add one day to include the entire end date
                        query += " AND E.CreatedDate <= @ToDate";
                    }
                }

                // Add ORDER BY at the end
                query += " ORDER BY E.ID DESC";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                await using (var cmd = new SqlCommand(query, con))
                {
                    // Add the userId parameter
                    cmd.Parameters.AddWithValue("@UserId", userId);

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

                                // Format DateTime values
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

                return Json(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error retrieving shift requests: {ex.Message}" });
            }
        }

        public async Task<IActionResult> DELETESHIFTREQUEST(int id)
        {
            try
            {
                string query = "DELETE FROM Emp_ShiftRequests WHERE ID = @ID";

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
                        message = "Shift not found."
                    });
                }

                return Json(new
                {
                    success = true,
                    message = "Shift deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        #endregion
        #region Leave Application Methods

        [HttpPost]
        public async Task<IActionResult> INSERTLeaveApp([FromBody] LeaveApplication1 data)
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

                    query = generator.GenerateInsertQuery(data, "Leave_Application", "ID");
                }
                else
                {
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    query = generator.GenerateUpdateQuery(
                        data,
                        "Leave_Application",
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
                    Message = isInsert ? "Leave saved successfully." : "Leave updated successfully."
                });
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return Conflict("A leave with the same code or name already exists.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }


        public async Task<IActionResult> GETLEAVE(string fromDate = null, string toDate = null)
        {
            try
            {
                // Get the logged-in user's ID from claims
                var loginUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(loginUserIdClaim))
                {
                    return Unauthorized("User not logged in");
                }

                int loginUserId = Convert.ToInt32(loginUserIdClaim);

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                // Base query with LEFT JOINs
                string query = @"SELECT LA.*, CM.CompanyName, US.FullName AS UserFullName, LM.LeaveName, 
                                (SELECT FullName FROM Users WHERE UserID = LA.ApprovedBy) AS ApprovedByName 
                         FROM [Leave_Application] AS LA 
                         LEFT JOIN CompanyMaster AS CM ON LA.CompanyID = CM.CompanyID 
                         LEFT JOIN Users AS US ON LA.UserID = US.UserID
                         LEFT JOIN Master_LeaveMaster AS LM ON LA.LeaveID = LM.LeaveID 
                         WHERE LA.UserID = @LoginUserId";

                // Add CreatedDate filter conditions
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParse(fromDate, out DateTime fromDateParsed))
                    {
                        query += " AND LA.CreatedDate >= @FromDate";
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParse(toDate, out DateTime toDateParsed))
                    {
                        // Add one day to include the entire end date
                        query += " AND LA.CreatedDate <= @ToDate";
                    }
                }

                // Add ORDER BY at the end
                query += " ORDER BY LA.ID DESC";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                await using (var cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@LoginUserId", loginUserId);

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

                                // Format DateTime values
                                if (value is DateTime dateValue)
                                {
                                    // Check if it's a date-only value (time is midnight)
                                    if (dateValue.TimeOfDay == TimeSpan.Zero)
                                    {
                                        row[columnName] = dateValue.ToString("dd/MM/yyyy");
                                    }
                                    else
                                    {
                                        // Include time for datetime values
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

                return Json(dataList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DELETELEAVE(int id)
        {
            try
            {
                string query = "DELETE FROM Leave_Application WHERE ID = @ID";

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
                        message = "Leave not found."
                    });
                }

                return Json(new
                {
                    success = true,
                    message = "Leave deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        public async Task<IActionResult> DeleteLeaveAPP([FromBody] LeaveApplication data)
        {
            try
            {
                string query = "DELETE FROM Leave_Application WHERE ID = @ID";

                await using var con = new SqlConnection(_configuration.GetConnectionString("ErpConnection"));
                await using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@ID", data.ID);

                await con.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                return Json(new { Success = true, Message = "Leave deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        #endregion
        #region NOTIFICATION
        public async Task<IActionResult> GETNOTIFICATIONS(string fromDate = null, string toDate = null)
        {
            try
            {
                // Get userId from claims
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int loginUserId))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "User not authenticated"
                    });
                }

                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var tableDataList = new List<object>();

                // Get all reporting users
                var reportingUserIds = await GetReportingUserIdsAsync(connectionString, loginUserId);

                if (!reportingUserIds.Any())
                {
                    return Ok(new
                    {
                        success = true,
                        data = new[]
                        {
                    new
                    {
                        NotifcationData = tableDataList
                    }
                }
                    });
                }

                // Process in batches of 1000 to avoid SQL parameter limits and memory issues
                const int batchSize = 1000;
                var batches = reportingUserIds.Select((id, index) => new { id, index })
                                              .GroupBy(x => x.index / batchSize)
                                              .Select(g => g.Select(x => x.id).ToList())
                                              .ToList();

                // Process each batch
                foreach (var batch in batches)
                {
                    // Create comma-separated list of userIds for this batch
                    string userIdList = string.Join(",", batch);

                    // Execute all queries in parallel for this batch with date filters
                    var tasks = new List<Task<object>>();

                    // Pass the query string directly with date filters
                    tasks.Add(GetTableDataAsync(connectionString, "Attendance_CorrectionRequests", userIdList, GetAttendanceCorrectionQuery(userIdList, fromDate, toDate)));
                    tasks.Add(GetTableDataAsync(connectionString, "Emp_ExpenseClaims", userIdList, GetExpenseClaimsQuery(userIdList, fromDate, toDate)));
                    tasks.Add(GetTableDataAsync(connectionString, "Emp_MissPunch", userIdList, GetMissPunchQuery(userIdList, fromDate, toDate)));
                    tasks.Add(GetTableDataAsync(connectionString, "Emp_Helpdesk_Ticket", userIdList, GetHelpdeskTicketQuery(userIdList, fromDate, toDate)));
                    tasks.Add(GetTableDataAsync(connectionString, "Emp_ShiftRequests", userIdList, GetShiftRequestsQuery(userIdList, fromDate, toDate)));
                    tasks.Add(GetTableDataAsync(connectionString, "Emp_OutPass", userIdList, GetOutPassQuery(userIdList, fromDate, toDate)));
                    tasks.Add(GetTableDataAsync(connectionString, "Emp_WorkRequest", userIdList, GetWorkRequestQuery(userIdList, fromDate, toDate)));
                    tasks.Add(GetTableDataAsync(connectionString, "Master_AssetDeployment", userIdList, GetAssetDeploymentQuery(userIdList, fromDate, toDate)));
                    tasks.Add(GetTableDataAsync(connectionString, "Master_ESkillPerformance", userIdList, GetSkillPerformanceQuery(userIdList, fromDate, toDate)));
                    tasks.Add(GetTableDataAsync(connectionString, "Leave_Application", userIdList, GetLeaveApplicationQuery(userIdList, fromDate, toDate)));

                    // Wait for all queries in this batch to complete
                    var results = await Task.WhenAll(tasks);

                    // Add all non-null results from this batch
                    foreach (var result in results.Where(r => r != null))
                    {
                        tableDataList.Add(result);
                    }
                }

                // Return in the EXACT format with JSON_F52E2B61-18A1-11d1-B105-00805F49916B wrapper
                return Ok(new { success = true, data = new[] { new { NotifcationData = tableDataList } } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error retrieving notifications",
                    error = ex.Message
                });
            }
        }
        // Helper class for notification details
        public class NotificationCountDetail
        {
            public string TableName { get; set; }
            public int NotificationCount { get; set; }
        }

        private async Task<List<int>> GetReportingUserIdsAsync(string connectionString, int loginUserId)
        {
            var userIds = new List<int>();

            const string query = @"
                         SELECT DISTINCT UserID 
                         FROM Master_EmpReportingTo 
                         WHERE LinkedUserID = @LoginUserId";

            await using var con = new SqlConnection(connectionString);
            await using var cmd = new SqlCommand(query, con);
            cmd.Parameters.AddWithValue("@LoginUserId", loginUserId);

            await con.OpenAsync();
            await using var rdr = await cmd.ExecuteReaderAsync();

            while (await rdr.ReadAsync())
            {
                userIds.Add(rdr.GetInt32(0));
            }

            return userIds;
        }

        // Fixed: Changed parameter from Func<string, string> to string
        private async Task<object> GetTableDataAsync(string connectionString, string tableName, string userIdList, string query)
        {
            try
            {
                await using var con = new SqlConnection(connectionString);
                await using var cmd = new SqlCommand(query, con);
                cmd.CommandTimeout = 300; // Increased timeout for big data

                await con.OpenAsync();
                var jsonResult = await cmd.ExecuteScalarAsync();

                object jsonData = null;
                if (jsonResult != null && jsonResult != DBNull.Value)
                {
                    string jsonString = jsonResult.ToString();
                    if (!string.IsNullOrEmpty(jsonString) && jsonString != "[]" && jsonString != "null")
                    {
                        jsonData = System.Text.Json.JsonSerializer.Deserialize<object>(jsonString);
                    }
                }

                return new
                {
                    TableName = tableName,
                    ModuleName = "Reporting Module",
                    JsonData = jsonData
                };
            }
            catch (Exception ex)
            {
                // Log error but don't fail the entire request
                Console.WriteLine($"Error fetching {tableName}: {ex.Message}");
                return null;
            }
        }

        // Query methods - keep them as they are
        private string GetAttendanceCorrectionQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T.*, U.Username, U2.FullName AS ApprovedByName
            FROM Attendance_CorrectionRequests T WITH (NOLOCK)
            LEFT JOIN Users U WITH (NOLOCK) ON T.UserID = U.UserID
            LEFT JOIN Users U2 WITH (NOLOCK) ON T.Approved_By = U2.UserID
            WHERE T.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES
        )";
        }

        private string GetExpenseClaimsQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T.*, U.Username, U2.FullName AS ApprovedByName
            FROM Emp_ExpenseClaims T WITH (NOLOCK)
            LEFT JOIN Users U WITH (NOLOCK) ON T.UserID = U.UserID
            LEFT JOIN Users U2 WITH (NOLOCK) ON T.Approved_By = U2.UserID
            WHERE T.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES 
        )";
        }

        private string GetMissPunchQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T.*, U.Username, U2.FullName AS ApprovedByName
            FROM Emp_MissPunch T WITH (NOLOCK)
            LEFT JOIN Users U WITH (NOLOCK) ON T.UserID = U.UserID
            LEFT JOIN Users U2 WITH (NOLOCK) ON T.Approved_By = U2.UserID
            WHERE T.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES 
        )";
        }

        private string GetHelpdeskTicketQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T0.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T0.*, T1.Username, T2.CompanyName, U2.FullName AS ApprovedByName
            FROM Emp_Helpdesk_Ticket T0 WITH (NOLOCK)
            LEFT JOIN Users T1 WITH (NOLOCK) ON T0.UserID = T1.UserID
            LEFT JOIN Users U2 WITH (NOLOCK) ON T0.ApprovedBy = U2.UserID
            LEFT JOIN CompanyMaster T2 WITH (NOLOCK) ON T0.CompanyID = T2.CompanyID
            WHERE T0.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES
        )";
        }

        private string GetShiftRequestsQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T0.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T0.*, T1.Username,
                   T2.ShiftName AS CurrentShiftName,
                   T3.ShiftName AS RequestedShiftName,
                   U.FullName AS ApprovedByName
            FROM Emp_ShiftRequests T0 WITH (NOLOCK)
            LEFT JOIN Users T1 WITH (NOLOCK) ON T0.UserID = T1.UserID
            LEFT JOIN Master_ShiftMaster T2 WITH (NOLOCK) ON T0.Current_ShiftID = T2.ShiftID
            LEFT JOIN Master_ShiftMaster T3 WITH (NOLOCK) ON T0.Requested_ShiftID = T3.ShiftID
            LEFT JOIN Users U WITH (NOLOCK) ON T0.Approved_By = U.UserID
            WHERE T0.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES
        )";
        }

        private string GetOutPassQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T0.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T0.*, T1.Username, T2.CompanyName, U2.FullName AS ApprovedByName
            FROM Emp_OutPass T0 WITH (NOLOCK)
            LEFT JOIN Users T1 WITH (NOLOCK) ON T0.UserID = T1.UserID
            LEFT JOIN CompanyMaster T2 WITH (NOLOCK) ON T0.CompanyID = T2.CompanyID
            LEFT JOIN Users U2 WITH (NOLOCK) ON T0.ApprovedBy = U2.UserID
            WHERE T0.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES
        )";
        }

        private string GetWorkRequestQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T.*, U.Username, U2.FullName AS ApprovedByName
            FROM Emp_WorkRequest T WITH (NOLOCK)
            LEFT JOIN Users U WITH (NOLOCK) ON T.UserID = U.UserID
            LEFT JOIN Users U2 WITH (NOLOCK) ON T.Approved_By = U2.UserID
            WHERE T.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES
        )";
        }

        private string GetAssetDeploymentQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T0.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T0.*, T1.Username, T2.DepartmentName, U2.FullName AS ApprovedByName
            FROM Master_AssetDeployment T0 WITH (NOLOCK)
            LEFT JOIN Users T1 WITH (NOLOCK) ON T0.UserID = T1.UserID
            LEFT JOIN Users U2 WITH (NOLOCK) ON T0.ApprovedByID = U2.UserID
            LEFT JOIN Master_DepartmentMaster T2 WITH (NOLOCK) ON T0.DepartmentID = T2.DepartmentID
            WHERE T0.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES
        )";
        }

        private string GetSkillPerformanceQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T0.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T0.*, T1.Username, T2.CompanyName
            FROM Master_ESkillPerformance T0 WITH (NOLOCK)
            LEFT JOIN Users T1 WITH (NOLOCK) ON T0.UserID = T1.UserID
            LEFT JOIN CompanyMaster T2 WITH (NOLOCK) ON T0.CompanyID = T2.CompanyID
            WHERE T0.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES
        )";
        }

        private string GetLeaveApplicationQuery(string userIdList, string fromDate, string toDate)
        {
            string dateFilter = BuildDateFilter("T0.CreatedDate", fromDate, toDate);
            return $@"
        SELECT (
            SELECT T0.*, T1.Username, T2.LeaveName, T3.CompanyName, U2.FullName AS ApprovedByName
            FROM Leave_Application T0 WITH (NOLOCK)
            LEFT JOIN Users T1 WITH (NOLOCK) ON T0.UserID = T1.UserID
            LEFT JOIN Users U2 WITH (NOLOCK) ON T0.ApprovedBy = U2.UserID
            LEFT JOIN Master_LeaveMaster T2 WITH (NOLOCK) ON T0.LeaveID = T2.LeaveID
            LEFT JOIN CompanyMaster T3 WITH (NOLOCK) ON T0.CompanyID = T3.CompanyID
            WHERE T0.UserID IN ({userIdList})
            {dateFilter}
            FOR JSON PATH, INCLUDE_NULL_VALUES
        )";
        }
        private string BuildDateFilter(string columnName, string fromDate, string toDate)
        {
            var conditions = new List<string>();

            if (!string.IsNullOrEmpty(fromDate))
            {
                // Make sure the date format matches SQL format
                conditions.Add($"CAST({columnName} AS DATE) >= '{fromDate}'");
            }

            if (!string.IsNullOrEmpty(toDate))
            {
                conditions.Add($"CAST({columnName} AS DATE) <= '{toDate}'");
            }

            if (conditions.Any())
            {
                return " AND " + string.Join(" AND ", conditions);
            }

            return string.Empty;
        }
        public async Task<IActionResult> UPDATENOTIFICATION([FromBody] UpdateRequestModel model)
        {
            try
            {
                if (model == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data"
                    });
                }

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                var userIdlogin = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity.Name;

                if (string.IsNullOrEmpty(userIdlogin))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "User not authenticated"
                    });
                }

                await using var con = new SqlConnection(connectionString);
                await con.OpenAsync();

                // Agar status C hai aur table Emp_ShiftRequests hai to pehle delete karo
                if (model.Status == "C" && model.TableName == "Emp_ShiftRequests")
                {
                    await DeleteRejectedShiftsFromRoster(con, model.RequestId, Convert.ToInt32(userIdlogin), userName);
                }

                // For Leave_Application - if status is R (Rejected), update Remark and Rejecteddate
                if (model.Status == "R" && model.TableName == "Leave_Application")
                {
                    await UpdateLeaveApplicationRejection(con, model.RequestId, model.RejectionReason, Convert.ToInt32(userIdlogin), userName);
                }
                else
                {
                    // Then update the notification/request status for other tables
                    await using var cmd = new SqlCommand("UpdateRequestDynamic", con);
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 300;

                    cmd.Parameters.Add("@TableName", SqlDbType.NVarChar, 200).Value = model.TableName;
                    cmd.Parameters.Add("@IdValue", SqlDbType.Int).Value = model.RequestId;
                    cmd.Parameters.Add("@Status", SqlDbType.Char, 1).Value = model.Status;
                    cmd.Parameters.Add("@UserIdLogin", SqlDbType.Int).Value = Convert.ToInt32(userIdlogin);
                    cmd.Parameters.Add("@Reason", SqlDbType.NVarChar, -1).Value = string.IsNullOrEmpty(model.RejectionReason) ? DBNull.Value : model.RejectionReason;

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();

                    if (rowsAffected == 0)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "No rows updated"
                        });
                    }
                }

                // If status is 'A' (Approved) and table is Emp_ShiftRequests, insert into Master_ShiftRoster
                if (model.Status == "A" && model.TableName == "Emp_ShiftRequests")
                {
                    await InsertApprovedShiftsIntoRoster(con, model.RequestId, Convert.ToInt32(userIdlogin), userName);
                }

                string message = "Updated successfully";
                if (model.Status == "A" && model.TableName == "Emp_ShiftRequests")
                    message = "Request approved and shifts added to roster successfully";
                else if (model.Status == "C" && model.TableName == "Emp_ShiftRequests")
                    message = "Request rejected and shifts removed from roster successfully";
                else if (model.Status == "R" && model.TableName == "Leave_Application")
                    message = "Leave request rejected successfully with reason";

                return Ok(new
                {
                    success = true,
                    message = message
                });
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

        // New method to handle Leave_Application rejection with Remark and Rejecteddate
        private async Task UpdateLeaveApplicationRejection(SqlConnection con, int requestId, string rejectionReason, int userId, string userName)
        {
            string updateQuery = @"
        UPDATE Leave_Application 
        SET Status = 'R',
            Remark = @Remark,
            Rejecteddate = GETDATE(),
            UpdatedByUId = @UserId,
            UpdatedByUName = @UserName,
            UpdatedDate = GETDATE()
        WHERE ID = @RequestId";

            await using var cmd = new SqlCommand(updateQuery, con);
            cmd.Parameters.Add("@RequestId", SqlDbType.Int).Value = requestId;
            cmd.Parameters.Add("@Remark", SqlDbType.NVarChar, -1).Value = string.IsNullOrEmpty(rejectionReason) ? DBNull.Value : rejectionReason;
            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 200).Value = userName;

            int rowsAffected = await cmd.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                throw new Exception("Leave application not found or could not be updated");
            }
        }

        private async Task DeleteRejectedShiftsFromRoster(SqlConnection con, int requestId, int userIdLogin, string userName)
        {
            // Pehle request ki details le lo (FromDate, ToDate, UserID)
            int userId = 0;
            DateTime fromDate = DateTime.MinValue;
            DateTime toDate = DateTime.MinValue;

            await using (var getDetailsCmd = new SqlCommand(@"
                    SELECT UserID, FromDate, ToDate 
                    FROM Emp_ShiftRequests 
                    WHERE ID = @RequestId", con))
                        {
                getDetailsCmd.Parameters.AddWithValue("@RequestId", requestId);

                await using var reader = await getDetailsCmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    userId = reader.GetInt32(reader.GetOrdinal("UserID"));
                    fromDate = reader.GetDateTime(reader.GetOrdinal("FromDate"));
                    toDate = reader.GetDateTime(reader.GetOrdinal("ToDate"));
                }
                await reader.CloseAsync();
            }

            if (userId > 0 && fromDate != DateTime.MinValue && toDate != DateTime.MinValue)
            {
                // Delete from Master_ShiftRoster
                await using var deleteCmd = new SqlCommand(@"
                DELETE FROM [Master_ShiftRoster]
                WHERE UserID = @UserId 
                AND RosterDate BETWEEN @FromDate AND @ToDate", con);

                deleteCmd.Parameters.AddWithValue("@UserId", userId);
                deleteCmd.Parameters.AddWithValue("@FromDate", fromDate);
                deleteCmd.Parameters.AddWithValue("@ToDate", toDate);

                int deletedCount = await deleteCmd.ExecuteNonQueryAsync();
            }
        }

        private async Task InsertApprovedShiftsIntoRoster(SqlConnection con, int requestId, int userIdLogin, string userName)
        {
            await using var cmd = new SqlCommand("sp_InsertApprovedShiftsIntoRoster", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandTimeout = 300;

            cmd.Parameters.AddWithValue("@RequestId", requestId);
            cmd.Parameters.AddWithValue("@UserIdLogin", userIdLogin);
            cmd.Parameters.AddWithValue("@UserName", userName ?? "System");

            await cmd.ExecuteNonQueryAsync();
        }

        // Model class
        public class UpdateRequestModel
        {
            public string TableName { get; set; }
            public int RequestId { get; set; }
            public string Status { get; set; } // 'A' for Approve, 'R' for Reject
            public string RejectionReason { get; set; }
        }
        #endregion
        #region Employee document
        [HttpPost]
        public async Task<IActionResult> UploadBulkDocuments()
        {
            try
            {
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                string userName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity.Name;
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var CompanyID = Convert.ToInt32(User.FindFirstValue("CompanyID"));
                var uploadedFiles = new List<string>();
                int uploadedCount = 0;

                // Get all uploaded files
                var files = Request.Form.Files;
                var documentTypes = JsonConvert.DeserializeObject<List<string>>(Request.Form["documentTypes"]);

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    // Start a transaction to ensure data consistency
                    using (var transaction = con.BeginTransaction())
                    {
                        try
                        {
                            foreach (var docType in documentTypes)
                            {
                                // First, delete existing records for this document type
                                string deleteQuery = @"DELETE FROM Attachment 
                                WHERE [CompanyID] = @CompanyID 
                                AND [UserID] = @UserID 
                                AND [OBJType] = @ObjType";

                                using (SqlCommand deleteCmd = new SqlCommand(deleteQuery, con, transaction))
                                {
                                    deleteCmd.Parameters.AddWithValue("@CompanyID", CompanyID);
                                    deleteCmd.Parameters.AddWithValue("@UserID", userId);
                                    deleteCmd.Parameters.AddWithValue("@ObjType", docType);
                                    await deleteCmd.ExecuteNonQueryAsync();
                                }

                                // Get files for this document type
                                var docFiles = files.Where(f => f.Name.StartsWith($"files_{docType}")).ToList();

                                // Insert new files for this document type
                                foreach (var file in docFiles)
                                {
                                    // Convert file to byte array (varbinary)
                                    byte[] imageBytes;
                                    using (var ms = new MemoryStream())
                                    {
                                        await file.CopyToAsync(ms);
                                        imageBytes = ms.ToArray();
                                    }

                                    // Insert into Attachment table
                                    string insertQuery = @"INSERT INTO Attachment 
                             ([CompanyID], [UserID], [OBJType], [Image], 
                              [CreatedByUId], [CreatedByUName], [CreatedDate], 
                              [UpdatedByUId], [UpdatedByUName], [UpdatedDate])
                             VALUES 
                             (@CompanyID, @UserID, @ObjType, @Image,
                              @CreatedByUId, @CreatedByUName, GETDATE(),
                              @UpdatedByUId, @UpdatedByUName, GETDATE())";

                                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, con, transaction))
                                    {
                                        insertCmd.Parameters.AddWithValue("@CompanyID", CompanyID);
                                        insertCmd.Parameters.AddWithValue("@UserID", userId);
                                        insertCmd.Parameters.AddWithValue("@ObjType", docType);
                                        insertCmd.Parameters.Add("@Image", SqlDbType.VarBinary, -1).Value = imageBytes;
                                        insertCmd.Parameters.AddWithValue("@CreatedByUId", userId);
                                        insertCmd.Parameters.AddWithValue("@CreatedByUName", userName);
                                        insertCmd.Parameters.AddWithValue("@UpdatedByUId", userId);
                                        insertCmd.Parameters.AddWithValue("@UpdatedByUName", userName);
                                        await insertCmd.ExecuteNonQueryAsync();
                                    }

                                    uploadedCount++;
                                }
                            }

                            // Commit the transaction if all operations succeed
                            transaction.Commit();
                        }
                        catch
                        {
                            // Rollback the transaction if any operation fails
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                return Json(new { success = true, uploadedCount = uploadedCount });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetUserDocuments()
        {
            try
            {
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                var result = new Dictionary<string, List<object>>();

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    string[] docTypes = { "Aadhar", "PAN", "PassBook" };

                    foreach (string docType in docTypes)
                    {
                        var images = new List<object>();

                        string query = @"SELECT AttachmentId,CompanyID,UserID,Image, CreatedDate, CreatedByUId, CreatedByUName,
                                  UpdatedByUId,UpdatedByUName,UpdatedDate,DocEntry FROM Attachment WHERE UserID = @UserID
                                 AND OBJType = @DocType AND Image IS NOT NULL ORDER BY CreatedDate DESC";

                        using (SqlCommand cmd = new SqlCommand(query, con))
                        {
                            cmd.Parameters.AddWithValue("@UserID", userId);
                            cmd.Parameters.AddWithValue("@DocType", docType);

                            using (var reader = await cmd.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    byte[] imageBytes = reader["Image"] as byte[];

                                    if (imageBytes != null && imageBytes.Length > 0)
                                    {
                                        string base64Image = Convert.ToBase64String(imageBytes);

                                        images.Add(new
                                        {
                                            AttachmentId = Convert.ToInt32(reader["AttachmentId"]), // ✅ IMPORTANT
                                            DocEntry = reader["DocEntry"] != DBNull.Value ? Convert.ToInt32(reader["DocEntry"]) : 0,
                                            CompanyID = reader["CompanyID"],
                                            UserID = reader["UserID"],
                                            ImageUrl = $"data:image/jpeg;base64,{base64Image}",
                                            FileName = $"{docType}_Image"
                                        });
                                    }
                                }
                            }
                        }

                        result[docType] = images;
                    }
                }

                return Json(new
                {
                    success = true,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
        public async Task<IActionResult> GetUserById()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    string query = @"
                SELECT U.*,A.AttachmentId, A.Image, A.UserImage, A.OBJType
                FROM Users U LEFT JOIN Attachment A ON U.UserID = A.UserID
                 AND A.OBJType = 'UPImage'WHERE U.UserID = @UserID";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userId);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (!reader.Read())
                                return NotFound();

                            var result = new Dictionary<string, object>();

                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string columnName = reader.GetName(i);
                                object value = reader.IsDBNull(i) ? null : reader.GetValue(i);

                                // Convert Image and UserImage to Base64
                                if ((columnName == "Image" || columnName == "UserImage") && value is byte[] imageBytes)
                                {
                                    value = "data:image/png;base64," + Convert.ToBase64String(imageBytes);
                                }

                                result[columnName] = value;
                            }

                            return Ok(result);
                        }
                    }
                }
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
        [HttpPost]
        public async Task<IActionResult> UpdateUser([FromBody] UserMaster model)
        {
            try
            {
                if (model == null || model.UserID == 0)
                {
                    return Json(new { success = false, message = "Invalid user data." });
                }

                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                string userName = User.FindFirstValue(ClaimTypes.Name) ?? "";
                int companyId = Convert.ToInt32(User.FindFirstValue("CompanyID"));

                var generator = new Genrate_Query();

                // Store image separately so it doesn't update Users table
                string imageBase64 = model.Image;
                model.Image = null;

                // Update Users table
                string query = generator.GenerateUpdateQuery(
                    model,
                    "Users",
                    "UserID",
                    model.UserID.ToString(),
                    ""
                );

                await ExecuteNonQueryAsync(query);

                // Insert/Update image only in database
                if (!string.IsNullOrWhiteSpace(imageBase64))
                {
                    using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                    {
                        await conn.OpenAsync();

                        int? attachmentId = null;

                        // Check if profile image already exists
                        using (SqlCommand checkCmd = new SqlCommand(@"
                    SELECT TOP 1 AttachmentId
                    FROM Attachment
                    WHERE UserID = @UserID
                      AND OBJType = 'UPImage'", conn))
                        {
                            checkCmd.Parameters.AddWithValue("@UserID", model.UserID);

                            object result = await checkCmd.ExecuteScalarAsync();

                            if (result != null && result != DBNull.Value)
                            {
                                attachmentId = Convert.ToInt32(result);
                            }
                        }

                        if (attachmentId.HasValue)
                        {
                            // Update existing image
                            using (SqlCommand updateCmd = new SqlCommand(@"
                        UPDATE Attachment
                        SET Image = @Image,
                            UserImage = @Image,
                            UpdatedByUId = @UpdatedByUId,
                            UpdatedByUName = @UpdatedByUName,
                            UpdatedDate = GETDATE()
                        WHERE AttachmentId = @AttachmentId", conn))
                            {
                                string base64 = imageBase64;

                                if (base64.Contains(","))
                                {
                                    base64 = base64.Substring(base64.IndexOf(',') + 1);
                                }

                                byte[] imageBytes = Convert.FromBase64String(base64);

                                updateCmd.Parameters.Add("@Image", SqlDbType.VarBinary).Value = imageBytes;
                                updateCmd.Parameters.AddWithValue("@UpdatedByUId", userId);
                                updateCmd.Parameters.AddWithValue("@UpdatedByUName", userName);
                                updateCmd.Parameters.AddWithValue("@AttachmentId", attachmentId.Value);

                                await updateCmd.ExecuteNonQueryAsync();
                            }
                        }
                        else
                        {
                            // Insert new image
                            using (SqlCommand insertCmd = new SqlCommand(@"
                        INSERT INTO Attachment
                        (
                            CompanyID,
                            UserID,
                            OBJType,
                            Image,
                            UserImage,
                            CreatedByUId,
                            CreatedByUName,
                            CreatedDate
                        )
                        VALUES
                        (
                            @CompanyID,
                            @UserID,
                            'UPImage',
                            @Image,
                            @Image,
                            @CreatedByUId,
                            @CreatedByUName,
                            GETDATE()
                        )", conn))
                            {
                                insertCmd.Parameters.AddWithValue("@CompanyID", companyId);
                                insertCmd.Parameters.AddWithValue("@UserID", model.UserID);
                                string base64 = imageBase64;

                                if (base64.Contains(","))
                                {
                                    base64 = base64.Substring(base64.IndexOf(',') + 1);
                                }

                                byte[] imageBytes = Convert.FromBase64String(base64);

                                insertCmd.Parameters.Add("@Image", SqlDbType.VarBinary).Value = imageBytes;
                                insertCmd.Parameters.AddWithValue("@CreatedByUId", userId);
                                insertCmd.Parameters.AddWithValue("@CreatedByUName", userName);

                                await insertCmd.ExecuteNonQueryAsync();
                            }
                        }
                    }
                }

                return Json(new
                {
                    success = true,
                    message = "User updated successfully."
                });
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
        private async Task<int> ExecuteNonQueryAsync(string query, Dictionary<string, object> parameters = null)
        {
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
            return await cmd.ExecuteNonQueryAsync();
        }
        #endregion
        [HttpGet]
        public async Task<IActionResult> GetNotificationCount()
        {
            try
            {
                // ✅ Get logged-in user ID dynamically from claims
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Json(new
                    {
                        success = false,
                        message = "User not authenticated"
                    });
                }

                using (var connection = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@LoginUserId", userId, DbType.Int32);

                    // Execute scalar since stored procedure returns single value
                    var totalCount = await connection.ExecuteScalarAsync<int>(
                        "sp_GetNotificationCountWithDetails",
                        parameters,
                        commandType: CommandType.StoredProcedure);

                    return Json(new
                    {
                        success = true,
                        notificationCount = totalCount
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error retrieving notification count",
                    error = ex.Message
                });
            }
        }

        public JsonResult GetSalarySlipData([FromBody] SalarySlipRequest request)
        {
            int companyId = int.Parse(User.FindFirstValue("CompanyID"));
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                using (var connection = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@UserID", userId, DbType.Int32);
                    parameters.Add("@CompanyID", companyId, DbType.Int32);
                    parameters.Add("@Month", request.Months, DbType.Int32);
                    parameters.Add("@Year", request.Year, DbType.Int32);

                    var result = connection.QueryFirstOrDefault(
                        "sp_GetEmployeePayslip_Full",
                        parameters,
                        commandType: CommandType.StoredProcedure
                    );

                    if (result == null)
                    {
                        return Json(new { success = false, message = "No data found for selected month/year" });
                    }

                    return Json(new { success = true, data = result });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while fetching salary slip data");
                return Json(new { success = false, message = "Something went wrong" });
            }
        }

        public class SalarySlipRequest
        {
            public int CompanyID { get; set; }
            public int UserID { get; set; }
            public int Months { get; set; }
            public int Year { get; set; }
        }
    }
}

    

