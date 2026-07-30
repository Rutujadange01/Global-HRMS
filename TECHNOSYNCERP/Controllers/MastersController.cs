using Dapper;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Text.Json;
using TECHNOSYNCERP.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static TECHNOSYNCERP.Controllers.EmployeeController;

namespace TECHNOSYNCERP.Controllers
{

    public class MastersController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<MastersController> _logger;

        public MastersController(ILogger<MastersController> logger, IConfiguration configuration)
        {
            _configuration = configuration;
            _logger = logger;
        }


        #region View Methods

        public IActionResult CompanyMaster()
        {
            // Get current user ID from claims or session
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                userIdClaim = HttpContext.Session.GetString("UserId");
            }

            bool hasCompany = false;

            if (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int userId))
            {
                string connectionStr = _configuration.GetConnectionString("ErpConnection");

                try
                {
                    using (SqlConnection con = new SqlConnection(connectionStr))
                    {
                        con.Open();

                        string query = @"
                    SELECT COUNT(1)
                    FROM Users U
                    WHERE U.UserID = @UserId
                    AND
                    (
                        U.CompanyID IS NOT NULL
                        OR EXISTS
                        (
                            SELECT 1
                            FROM CompanyMaster C
                            WHERE C.CreatedByUId = @UserId
                        )
                    )";

                        using (SqlCommand cmd = new SqlCommand(query, con))
                        {
                            cmd.Parameters.AddWithValue("@UserId", userId);
                            int count = (int)cmd.ExecuteScalar();
                            hasCompany = count > 0;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error checking company for user {UserId}", userId);
                    hasCompany = false;
                }
            }

            // Pass to view
            ViewBag.HasCompany = hasCompany;

            return View();
        }

        [MenuAuthorize("DM")]
        public IActionResult Department() => View();

        [MenuAuthorize("BM")]
        public IActionResult BranchMaster() => View();

        [MenuAuthorize("SM")]
        public IActionResult ShiftMaster() => View();

        [MenuAuthorize("LM")]
        public IActionResult LeaveMaster() => View();

        [MenuAuthorize("USER")]
        public IActionResult Users() => View();

        [MenuAuthorize("HM")]
        public IActionResult HolidayMaster() => View();

        [MenuAuthorize("CM")]
        public IActionResult CountryMaster() => View();

        [MenuAuthorize("STM")]
        public IActionResult StateMaster() => View();

        [MenuAuthorize("EDA")]
        public IActionResult AttendanceDaily() => View();
        public IActionResult EmployeeMaster() => View();

        [MenuAuthorize("CGM")]
        public IActionResult CategoryMaster() => View();
        public IActionResult ShiftGroupMaster() => View();

        [MenuAuthorize("SC")]
        public IActionResult SalaryComponents() => View();

        [MenuAuthorize("SSR")]
        public IActionResult ShiftRoster() => View();

        [MenuAuthorize("SP")]
        public IActionResult MasterESkillPerformance() => View();

        [MenuAuthorize("AM")]
        public IActionResult AssetMaster() => View();

        [MenuAuthorize("FYQ")]
        public IActionResult FinalYearQuarte() => View();

        [MenuAuthorize("AD")]
        public IActionResult ADeployement() => View();

        [MenuAuthorize("BAM")]
        public IActionResult BankMaster() => View();
        [MenuAuthorize("OL")]
        public IActionResult OfferLetter() => View();
        [MenuAuthorize("CR")]
        public IActionResult CandidateRegistration() => View();

        #endregion
        #region Helper Methods
        private int GetCurrentUserId() => Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        private string GetCurrentUserName() => User.FindFirstValue(ClaimTypes.Name) ?? "System";
        private int GetCompanyId() => Convert.ToInt32(User.FindFirstValue("CompanyID") ?? "0");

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
        private async Task<object> ExecuteScalarAsync(string query, Dictionary<string, object> parameters = null)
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
            return await cmd.ExecuteScalarAsync();
        }
        #endregion
        #region User
        public async Task<IActionResult> GETUSERS()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                string query = @"SELECT E.*,B.BranchName,D.DepartmentName AS Department,C.CompanyName,A.AttachmentId,
                                    A.OBJType,A.Image,A.UserImage, A.CreatedDate AS AttachmentCreatedDate FROM Users E
                                LEFT JOIN Master_BranchMaster B ON E.BranchID = B.BranchID
                                LEFT JOIN Master_DepartmentMaster D ON E.DepartmentID = D.DepartmentID
                                LEFT JOIN CompanyMaster C ON E.CompanyID = C.CompanyID
                                OUTER APPLY
                                (
                                    SELECT TOP 1 * FROM Attachment A WHERE A.UserID = E.UserID ORDER BY A.CreatedDate DESC
                                ) A
                                WHERE C.CreatedByUId =@userId
                                    OR C.CreatedByUId IN
                                    (
                                        SELECT UserID FROM Users WHERE CreatedUserID = @userId
                                    )
                                    OR C.CompanyID IN
                                    (
                                        SELECT CompanyID FROM Users WHERE UserID = @userId
                                    );";
                var parameters = new Dictionary<string, object> { { "userId", userId } };
                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@userId", userId);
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
                                    else if (value is decimal decimalValue && columnName == "MonthlyPayAmt")
                                    {

                                        row[columnName] = decimalValue;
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
        public async Task<IActionResult> GetUserDocumentsto(int userId)
        {
            try
            {

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                var result = new Dictionary<string, List<object>>();

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    string[] docTypes = { "Aadhar", "PAN", "PassBook" };

                    foreach (string docType in docTypes)
                    {
                        var images = new List<object>();

                        string query = @" SELECT *FROM Attachment  WHERE UserID = @UserID AND OBJType= @DocType";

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
        public class DeleteUserRequest
        {
            public string Id { get; set; }
        }
        [HttpPost]
        public async Task<IActionResult> DELETEUSER(DeleteUserRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request?.Id))
                {
                    return Json(new { success = false, message = "Invalid User Id" });
                }

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();

                    string query = "DELETE FROM Users WHERE UserID = @UserID";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@UserID", request.Id);

                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            return Json(new { success = false, message = "User not found." });
                        }
                    }
                }

                return Json(new { success = true, message = "User deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        public IActionResult CREATEUSER([FromBody] EmployeeWithAttachmentsPayload payload)
        {
            if (payload == null || payload.FormData == null)
            {
                return Json(new { success = false, message = "Invalid payload" });
            }

            string connectionString = _configuration.GetConnectionString("ErpConnection");
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name) ?? "";

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                con.Open();
                using (SqlTransaction transaction = con.BeginTransaction())
                {
                    try
                    {
                        int generatedEmpId;
                        var employee = payload.FormData;
                        Genrate_Query generator = new Genrate_Query();

                        bool isInsert = false;

                        if (employee.UserID == null || employee.UserID == 0)
                        {
                            isInsert = true;

                            employee.CreatedOn = DateTime.Now;
                            employee.CreatedUserID = userId;
                            employee.UpdatedOn = DateTime.Now;
                            employee.UpdatedUserID = userId;
                            employee.UserID = 0;

                            string insertEmpQuery = generator.GenerateInsertQuery(
                                employee,
                                "[Users]",
                                "UserID"
                            );

                            using (SqlCommand cmd = new SqlCommand(
                                insertEmpQuery + "; SELECT SCOPE_IDENTITY();", con, transaction))
                            {
                                generatedEmpId = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                        }
                        else
                        {
                            employee.UpdatedOn = DateTime.Now;
                            employee.UpdatedUserID = userId;


                            string updateEmpQuery = generator.GenerateUpdateQuery(
                                employee,
                                "[Users]",
                                "UserID",
                                employee.UserID.ToString(),
                                ""
                            );

                            using (SqlCommand cmd = new SqlCommand(updateEmpQuery, con, transaction))
                            {
                                cmd.ExecuteNonQuery();
                            }


                            string dorUpdateQuery = @"
                            UPDATE Users 
                            SET DOR = @DOR 
                            WHERE UserID = @UserID";

                            using (SqlCommand cmd = new SqlCommand(dorUpdateQuery, con, transaction))
                            {
                                cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = employee.UserID;

                                if (employee.Status == "W")
                                {
                                    cmd.Parameters.Add("@DOR", SqlDbType.Date).Value = DBNull.Value;
                                }
                                else
                                {
                                    cmd.Parameters.Add("@DOR", SqlDbType.Date).Value =
                                        (object?)employee.DOR ?? DBNull.Value;
                                }

                                cmd.ExecuteNonQuery();
                            }

                            generatedEmpId = employee.UserID.Value;
                        }

                        // Handle Reporting To entries from LinkedUserID string
                        if (!string.IsNullOrEmpty(employee.LinkedUserID))
                        {
                            // Split the comma-separated string and clean up values
                            var linkedUserIds = employee.LinkedUserID
                                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                                .Select(id => id.Trim())
                                .Where(id => !string.IsNullOrEmpty(id))
                                .ToList();

                            if (linkedUserIds.Any())
                            {
                                // First, delete existing reporting entries for this user (if updating)
                                if (!isInsert)
                                {
                                    string deleteReportingQuery = "DELETE FROM Master_EmpReportingTo WHERE UserID = @UserID";
                                    using (SqlCommand cmd = new SqlCommand(deleteReportingQuery, con, transaction))
                                    {
                                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = generatedEmpId;
                                        cmd.ExecuteNonQuery();
                                    }
                                }

                                // Parse DefaultUserID to int once before the loop
                                int? defaultUserIdValue = null;
                                if (!string.IsNullOrEmpty(employee.DefaultUserID.ToString()))
                                {
                                    if (int.TryParse(employee.DefaultUserID.ToString(), out int parsedValue))
                                    {
                                        defaultUserIdValue = parsedValue;
                                    }
                                }

                                // Insert multiple rows - one for each LinkedUserID
                                foreach (var linkedUserId in linkedUserIds)
                                {
                                    // Skip if the value is not a valid integer
                                    if (int.TryParse(linkedUserId, out int linkedUserIdValue))
                                    {
                                        // Determine if this is the default reporting user
                                        string isReporting = "N"; // Default to N

                                        // Check if this linkedUserId matches the DefaultUserID
                                        if (defaultUserIdValue.HasValue &&
                                            linkedUserIdValue == defaultUserIdValue.Value)
                                        {
                                            isReporting = "Y";
                                        }

                                        string insertReportingQuery = @"
                                                   INSERT INTO Master_EmpReportingTo 
                                                   (UserID, LinkedUserID, IsReporting,
                                                    CreatedByUId, CreatedByUName, CreatedDate,
                                                    UpdatedByUId, UpdatedByUName, UpdatedDate)
                                                   VALUES 
                                                   (@UserID, @LinkedUserID, @IsReporting,
                                                    @CreatedByUId, @CreatedByUName, @CreatedDate,
                                                    @UpdatedByUId, @UpdatedByUName, @UpdatedDate)";

                                        using (SqlCommand cmd = new SqlCommand(insertReportingQuery, con, transaction))
                                        {
                                            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = generatedEmpId;
                                            cmd.Parameters.Add("@LinkedUserID", SqlDbType.Int).Value = linkedUserIdValue;
                                            cmd.Parameters.Add("@IsReporting", SqlDbType.VarChar, 1).Value = isReporting;

                                            cmd.Parameters.Add("@CreatedByUId", SqlDbType.VarChar, 50).Value = userId.ToString();
                                            cmd.Parameters.Add("@CreatedByUName", SqlDbType.VarChar, 100).Value = userName;
                                            cmd.Parameters.Add("@CreatedDate", SqlDbType.DateTime).Value = DateTime.Now;

                                            cmd.Parameters.Add("@UpdatedByUId", SqlDbType.VarChar, 50).Value = userId.ToString();
                                            cmd.Parameters.Add("@UpdatedByUName", SqlDbType.VarChar, 100).Value = userName;
                                            cmd.Parameters.Add("@UpdatedDate", SqlDbType.DateTime).Value = DateTime.Now;

                                            cmd.ExecuteNonQuery();
                                        }
                                    }
                                }
                            }
                        }

                        // Handle Attachments (your existing code remains the same)
                        if (payload.Attachments != null && payload.Attachments.Any())
                        {
                            foreach (var attachment in payload.Attachments)
                            {
                                byte[] imageBytes = null;
                                if (!string.IsNullOrEmpty(attachment.Image))
                                {
                                    string base64 = attachment.Image.Contains("base64,")
                                        ? attachment.Image.Split("base64,")[1]
                                        : attachment.Image;

                                    imageBytes = Convert.FromBase64String(base64);
                                }

                                byte[] userImageBytes = null;
                                if (!string.IsNullOrEmpty(attachment.UserImage))
                                {
                                    string base64 = attachment.UserImage.Contains("base64,")
                                        ? attachment.UserImage.Split("base64,")[1]
                                        : attachment.UserImage;

                                    userImageBytes = Convert.FromBase64String(base64);
                                }

                                if (attachment.AttachmentID > 0)
                                {
                                    string updateAttachmentQuery = @"
                           UPDATE Attachment SET
                               Image = @Image,
                               UserImage = @UserImage,
                               UpdatedDate = @UpdatedDate,
                               UpdatedByUId = @UpdatedByUId,
                               UpdatedByUName = @UpdatedByUName
                           WHERE AttachmentID = @AttachmentID";

                                    using (SqlCommand cmd = new SqlCommand(updateAttachmentQuery, con, transaction))
                                    {
                                        cmd.Parameters.Add("@AttachmentID", SqlDbType.Int).Value = attachment.AttachmentID;
                                        cmd.Parameters.Add("@Image", SqlDbType.VarBinary, -1).Value = imageBytes ?? (object)DBNull.Value;
                                        cmd.Parameters.Add("@UserImage", SqlDbType.VarBinary, -1).Value = userImageBytes ?? (object)DBNull.Value;
                                        cmd.Parameters.Add("@UpdatedDate", SqlDbType.DateTime).Value = DateTime.Now;
                                        cmd.Parameters.Add("@UpdatedByUId", SqlDbType.VarChar, 50).Value = userId.ToString();
                                        cmd.Parameters.Add("@UpdatedByUName", SqlDbType.VarChar, 100).Value = userName;

                                        cmd.ExecuteNonQuery();
                                    }
                                }
                                else
                                {
                                    string insertAttachmentQuery = @"
                           INSERT INTO Attachment
                           (UserID, CompanyID, OBJType, Image, UserImage,
                            CreatedDate, CreatedByUId, CreatedByUName,
                            UpdatedDate, UpdatedByUId, UpdatedByUName)
                           VALUES
                           (@UserID, @CompanyID, @OBJType, @Image, @UserImage,
                            @CreatedDate, @CreatedByUId, @CreatedByUName,
                            @UpdatedDate, @UpdatedByUId, @UpdatedByUName)";

                                    using (SqlCommand cmd = new SqlCommand(insertAttachmentQuery, con, transaction))
                                    {
                                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = generatedEmpId;
                                        cmd.Parameters.Add("@CompanyID", SqlDbType.Int).Value = attachment.CompanyID;
                                        cmd.Parameters.Add("@OBJType", SqlDbType.VarChar, 50).Value = attachment.OBJType ?? "";
                                        cmd.Parameters.Add("@Image", SqlDbType.VarBinary, -1).Value = imageBytes ?? (object)DBNull.Value;
                                        cmd.Parameters.Add("@UserImage", SqlDbType.VarBinary, -1).Value = userImageBytes ?? (object)DBNull.Value;
                                        cmd.Parameters.Add("@CreatedDate", SqlDbType.DateTime).Value = DateTime.Now;
                                        cmd.Parameters.Add("@CreatedByUId", SqlDbType.VarChar, 50).Value = userId.ToString();
                                        cmd.Parameters.Add("@CreatedByUName", SqlDbType.VarChar, 100).Value = userName;
                                        cmd.Parameters.Add("@UpdatedDate", SqlDbType.DateTime).Value = DateTime.Now;
                                        cmd.Parameters.Add("@UpdatedByUId", SqlDbType.VarChar, 50).Value = userId.ToString();
                                        cmd.Parameters.Add("@UpdatedByUName", SqlDbType.VarChar, 100).Value = userName;

                                        cmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }

                        transaction.Commit();

                        return Json(new
                        {
                            success = true,
                            message = isInsert ? "User saved successfully" : "Employee updated successfully",
                            UserID = generatedEmpId
                        });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return Json(new
                        {
                            success = false,
                            message = "Error saving employee and attachments",
                            error = ex.Message
                        });
                    }
                }
            }
        }
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                using (var conn = new SqlConnection(connectionString))
                {
                    // Check if user exists and verify current password
                    var user = await conn.QueryFirstOrDefaultAsync(
                        "SELECT UserID, PasswordHash FROM [Users] WHERE Username = @Username",
                        new { request.Username });

                    if (user == null)
                        return BadRequest(new { success = false, message = "Username not found" });

                    // Verify current password (plain text comparison)
                    if (user.PasswordHash != request.ExistingPassword)
                        return BadRequest(new { success = false, message = "Current password is incorrect" });

                    // Update to new password
                    int rowsAffected = await conn.ExecuteAsync(
                        @"UPDATE [Users] 
                   SET PasswordHash = @NewPassword, 
                       UpdatedOn = @UpdatedOn 
                   WHERE UserID = @UserID",
                        new
                        {
                            NewPassword = request.NewPassword,
                            UpdatedOn = DateTime.Now,
                            UserID = user.UserID
                        });

                    if (rowsAffected > 0)
                        return Ok(new { success = true, message = "Password reset successfully" });
                    else
                        return BadRequest(new { success = false, message = "Failed to update password" });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Country Master
        [HttpGet]
        public async Task<IActionResult> GETCOUNTRY()
        {
            try
            {
                string query = "SELECT * FROM CounMaster ORDER BY Coun_Id DESC";
                var data = await ExecuteReaderAsync(query);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> INSERTCOUNTRY([FromBody] object payload)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                List<CounMaster> countries;

                // Convert payload to List
                if (payload.ToString().Trim().StartsWith("["))
                {
                    countries = Newtonsoft.Json.JsonConvert.DeserializeObject<List<CounMaster>>(payload.ToString());
                }
                else
                {
                    var single = Newtonsoft.Json.JsonConvert.DeserializeObject<CounMaster>(payload.ToString());
                    countries = new List<CounMaster> { single };
                }

                foreach (var data in countries)
                {
                    data.CreatedDate = DateTime.Now;
                    data.CretedByUId = userId;
                    data.CretedByUName = userName;
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    string query;

                    if (data.Coun_Id == 0)
                    {
                        data.Coun_Id = null;
                        query = generator.GenerateInsertQuery(data, "CounMaster", "Coun_Id");
                    }
                    else
                    {
                        query = generator.GenerateUpdateQuery(data, "CounMaster", "Coun_Id", data.Coun_Id.ToString(), "");
                    }

                    await ExecuteNonQueryAsync(query);
                }

                return Json(new { Success = true, Message = "Country saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETECOUNTRY([FromBody] int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "CounMaster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region State Master
        [HttpGet]
        public async Task<IActionResult> GETSTATES()
        {
            try
            {
                string query = @"
                    SELECT s.*, c.Name AS CountryName 
                    FROM StateMaster s
                    LEFT JOIN CounMaster c ON s.Coun_Id = c.Coun_Id 
                    ORDER BY s.Stat_Id DESC";
                var data = await ExecuteReaderAsync(query);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETSTATEBYCOUNTRY(int id)
        {
            try
            {
                string query = "SELECT * FROM StateMaster WHERE Coun_Id = @CounId";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@CounId", id } });
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> SAVESTATE([FromBody] STATE data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                // Check duplicate
                string checkQuery = @"
                    SELECT COUNT(*) FROM StateMaster 
                    WHERE Code = @Code AND Coun_Id = @Coun_Id 
                    AND (Stat_Id <> @Stat_Id OR @Stat_Id = 0)";

                var checkParams = new Dictionary<string, object>
                {
                    { "@Code", data.Code },
                    { "@Coun_Id", data.Coun_Id },
                    { "@Stat_Id", data.Stat_Id }
                };

                var count = Convert.ToInt32(await ExecuteScalarAsync(checkQuery, checkParams));
                if (count > 0)
                {
                    return Conflict(new { Success = false, Message = "State code already exists for this country." });
                }

                data.CreatedDate = DateTime.Now;
                data.CretedByUId = userId;
                data.CretedByUName = userName;
                data.UpdatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;

                string query;
                if (data.Stat_Id == 0)
                {
                    query = generator.GenerateInsertQuery(data, "StateMaster", "Stat_Id");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "StateMaster", "Stat_Id", data.Stat_Id.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "State saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETESTATE(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "StateMaster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion  
        #region Company Master
        [HttpGet]
        public async Task<IActionResult> GETCOMPANY()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @"SELECT C.*, A.AttachmentId,A.Image, A.CreatedDate FROM CompanyMaster C
                                    OUTER APPLY
                                    (
                                        SELECT TOP 1 * FROM Attachment A WHERE A.CompanyID = C.CompanyID
                                        AND A.OBJType = 'COMP'ORDER BY A.CreatedDate DESC
                                    ) A
                                    WHERE C.CreatedByUId = @userId
                                        OR C.CreatedByUId IN
                                        (
                                            SELECT UserID FROM Users WHERE CreatedUserID = @userId
                                        )
                                        OR C.CompanyID IN
                                        (
                                            SELECT CompanyID FROM Users WHERE UserID = @userId
                                        );";
                var parameters = new Dictionary<string, object> { { "userId", userId } };

                var data = await ExecuteReaderAsync(query, parameters);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETCOMPANYBYID(int id)
        {
            try
            {
                string query = "SELECT * FROM CompanyMaster WHERE CompanyID = @CompanyID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@CompanyID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> CREATECOMPANY([FromBody] CompanyWithAttachmentsPayload payload)
        {
            if (payload?.FormData == null)
            {
                return Json(new { success = false, message = "Invalid payload" });
            }

            string connectionString = _configuration.GetConnectionString("ErpConnection");
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            string userName = User.FindFirstValue(ClaimTypes.Name) ?? "";
            string companyIdValue = User.FindFirstValue("CompanyID");
            int logincompanyId = string.IsNullOrEmpty(companyIdValue) ? 0 : Convert.ToInt32(companyIdValue);

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                await con.OpenAsync();

                using (SqlTransaction transaction = con.BeginTransaction())
                {
                    try
                    {
                        var company = payload.FormData;
                        company.CreatedByUId = userId;
                        int generatedCompanyId = 0;

                        bool isInsert = string.IsNullOrWhiteSpace(company.CompanyID) || company.CompanyID == "0";

                        Genrate_Query generator = new Genrate_Query();

                        // =========================
                        // COMPANY INSERT / UPDATE
                        // =========================
                        if (isInsert)
                        {
                            string insertQuery = generator.GenerateInsertQuery(
                                company,
                                "[CompanyMaster]",
                                "CompanyID"
                            );

                            using (SqlCommand cmd = new SqlCommand(insertQuery + "; SELECT SCOPE_IDENTITY();", con, transaction))
                            {
                                generatedCompanyId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                            }
                        }
                        else
                        {
                            string updateQuery = generator.GenerateUpdateQuery(
                                company,
                                "[CompanyMaster]",
                                "CompanyID",
                                company.CompanyID.ToString(),
                                ""
                            );

                            using (SqlCommand cmd = new SqlCommand(updateQuery, con, transaction))
                            {
                                await cmd.ExecuteNonQueryAsync();
                            }

                            generatedCompanyId = Convert.ToInt32(company.CompanyID);
                        }

                        // =========================
                        // ATTACHMENTS (DELETE + INSERT)
                        // =========================
                        if (payload.Attachments != null && payload.Attachments.Any())
                        {
                            // ✅ Delete old attachments ONCE
                            string deleteQuery = "DELETE FROM Attachment WHERE CompanyID = @CompanyID";

                            using (SqlCommand deleteCmd = new SqlCommand(deleteQuery, con, transaction))
                            {
                                deleteCmd.Parameters.Add("@CompanyID", SqlDbType.Int).Value = generatedCompanyId;
                                await deleteCmd.ExecuteNonQueryAsync();
                            }

                            foreach (var attachment in payload.Attachments)
                            {
                                byte[] imageBytes = null;

                                // Convert Base64 to Byte[]
                                if (!string.IsNullOrEmpty(attachment.Image))
                                {
                                    try
                                    {
                                        string base64 = attachment.Image.Contains("base64,")
                                            ? attachment.Image.Split("base64,")[1]
                                            : attachment.Image;

                                        imageBytes = Convert.FromBase64String(base64);
                                    }
                                    catch
                                    {
                                        imageBytes = null;
                                    }
                                }

                                string insertAttachmentQuery = @"
                            INSERT INTO Attachment
                            (UserID, CompanyID, OBJType, Image,
                             CreatedDate, CreatedByUId, CreatedByUName,
                             UpdatedDate, UpdatedByUId, UpdatedByUName)
                            VALUES
                            (@UserID, @CompanyID, @OBJType, @Image,
                             @CreatedDate, @CreatedByUId, @CreatedByUName,
                             @UpdatedDate, @UpdatedByUId, @UpdatedByUName)";

                                using (SqlCommand cmd = new SqlCommand(insertAttachmentQuery, con, transaction))
                                {
                                    cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                                    cmd.Parameters.Add("@CompanyID", SqlDbType.Int).Value = generatedCompanyId;
                                    cmd.Parameters.Add("@OBJType", SqlDbType.VarChar, 50).Value = attachment.OBJType ?? "COMP";
                                    cmd.Parameters.Add("@Image", SqlDbType.VarBinary, -1).Value = (object)imageBytes ?? DBNull.Value;

                                    cmd.Parameters.Add("@CreatedDate", SqlDbType.DateTime).Value = DateTime.Now;
                                    cmd.Parameters.Add("@CreatedByUId", SqlDbType.VarChar, 50).Value = userId.ToString();
                                    cmd.Parameters.Add("@CreatedByUName", SqlDbType.VarChar, 100).Value = userName;

                                    cmd.Parameters.Add("@UpdatedDate", SqlDbType.DateTime).Value = DateTime.Now;
                                    cmd.Parameters.Add("@UpdatedByUId", SqlDbType.VarChar, 50).Value = userId.ToString();
                                    cmd.Parameters.Add("@UpdatedByUName", SqlDbType.VarChar, 100).Value = userName;

                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }
                        }

                        // =========================
                        // UPDATE USER'S COMPANYID (USING SAME TRANSACTION)
                        // =========================
                        if (isInsert && (logincompanyId == 0 || logincompanyId == null))
                        {
                            // ✅ Directly execute using the same connection and transaction
                            using (SqlCommand cmd = new SqlCommand("usp_UpdateUserCompany", con, transaction))
                            {
                                cmd.CommandType = CommandType.StoredProcedure;
                                cmd.Parameters.AddWithValue("@UserId", userId);
                                cmd.Parameters.AddWithValue("@CompanyId", generatedCompanyId);

                                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                                if (rowsAffected == 0)
                                {
                                    throw new Exception("User not found. Company creation rolled back.");
                                }
                            }
                        }

                        transaction.Commit();

                        return Json(new
                        {
                            success = true,
                            message = isInsert ? "Company created successfully" : "Company updated successfully",
                            companyId = generatedCompanyId,
                            CreatedByUId = userId
                        });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();

                        return StatusCode(500, new
                        {
                            success = false,
                            message = "Error saving company and attachments",
                            error = ex.Message
                        });
                    }
                }
            }
        }

        // Keep this method for external API calls if needed
        [HttpPost]
        public JsonResult UpdateUserCompany(int userId, int companyId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("usp_UpdateUserCompany", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@CompanyId", companyId);

                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            return Json(new { success = true, message = "User updated successfully" });
                        }
                        else
                        {
                            return Json(new { success = false, message = "User not found or update failed" });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETECOMPANY(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();

                    // 1. Delete attachments first
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM Attachment WHERE CompanyID = @CompanyID", con))
                    {
                        cmd.Parameters.AddWithValue("@CompanyID", id);
                        await cmd.ExecuteNonQueryAsync();
                    }

                    // 2. Delete company
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "CompanyMaster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "Data deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        #endregion
        #region Department Master
        [HttpGet]
        public async Task<IActionResult> GETDEPARTMENT()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                string query = @"SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                                SELECT T0.*, C.CompanyName, B.BranchName 
                                FROM Master_DepartmentMaster T0 WITH (NOLOCK)
                                LEFT JOIN CompanyMaster C WITH (NOLOCK) ON T0.CompanyID = C.CompanyID
                                LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON T0.BranchID = B.BranchID
                                WHERE
                                    T0.CreatedByUId = @userId
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = T0.CreatedByUId AND CreatedUserID = @userId)
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = T0.CompanyID AND UserID = @userId)
                                ORDER BY T0.DepartmentID DESC
                                OPTION (RECOMPILE);";

                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETDEPARTMENTBYC(int companyId)
        {
            try
            {
                string query = @"
                    SELECT * FROM Master_DepartmentMaster where CompanyID=@CompanyID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@CompanyID", companyId } });
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETDEPARTMENTBYID(int id)
        {
            try
            {
                string query = "SELECT * FROM Master_DepartmentMaster WHERE DepartmentID = @DepartmentID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@DepartmentID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> SAVEDEPARTMENT([FromBody] Department data)
        {
            try
            {
                var userId = GetCurrentUserId().ToString();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedDate = DateTime.Now;
                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.UpdatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;

                string query;
                if (string.IsNullOrEmpty(data.DepartmentID?.ToString()) || data.DepartmentID == "0")
                {
                    data.DepartmentID = null;
                    query = generator.GenerateInsertQuery(data, "Master_DepartmentMaster", "DepartmentID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_DepartmentMaster", "DepartmentID", data.DepartmentID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Department saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEDEPARTMENT(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "Master_DepartmentMaster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Shift Master
        [HttpGet]
        public async Task<IActionResult> GETSHIFT()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @"SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                                SELECT S.*, C.CompanyName, B.BranchName 
                                FROM Master_ShiftMaster S WITH (NOLOCK)
                                LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON S.BranchID = B.BranchID
                                LEFT JOIN CompanyMaster C WITH (NOLOCK) ON S.CompanyID = C.CompanyID
                                WHERE
                                    C.CreatedByUId = @userId
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = C.CreatedByUId AND CreatedUserID = @userId)
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = C.CompanyID AND UserID = @userId)
                                ORDER BY S.ShiftID DESC
                                OPTION (RECOMPILE);";
                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETSHIFTBYCOMP(int companyId)
        {
            try
            {
                // Make sure companyId is valid
                if (companyId <= 0)
                {
                    return Json(new List<object>()); // Return empty list
                }

                string query = "SELECT * FROM Master_ShiftMaster WHERE CompanyID = @CompanyID ORDER BY ShiftID DESC";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@CompanyID", companyId } });
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> CREATESHIFT([FromBody] ShiftMaster data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.CreatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;
                data.UpdatedDate = DateTime.Now;

                string query;
                if (data.ShiftID == 0)
                {
                    data.ShiftID = null;
                    query = generator.GenerateInsertQuery(data, "Master_ShiftMaster", "ShiftID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_ShiftMaster", "ShiftID", data.ShiftID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Shift saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETESHIFT(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "Master_ShiftMaster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Leave Master
        [HttpGet]
        public async Task<IActionResult> GETLEAVEMASTER()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @"SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                                SELECT l.*, c.CompanyName, B.BranchName 
                                FROM Master_LeaveMaster l WITH (NOLOCK)
                                LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON l.BranchID = B.BranchID
                                LEFT JOIN CompanyMaster c WITH (NOLOCK) ON c.CompanyID = l.CompanyID
                                WHERE
                                    c.CreatedByUId = @userId
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = c.CreatedByUId AND CreatedUserID = @userId)
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = c.CompanyID AND UserID = @userId)
                                ORDER BY l.LeaveID DESC
                                OPTION (RECOMPILE);";
                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETLEAVEMASTERBYID(int id)
        {
            try
            {
                string query = "SELECT * FROM Master_LeaveMaster WHERE LeaveID = @LeaveID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@LeaveID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> SAVELEAVEMASTER([FromBody] LeaveMaster data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.CreatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;
                data.UpdatedDate = DateTime.Now;

                string query;
                if (data.LeaveID == 0)
                {
                    data.LeaveID = 0;
                    query = generator.GenerateInsertQuery(data, "Master_LeaveMaster", "LeaveID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_LeaveMaster", "LeaveID", data.LeaveID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Leave saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETELEAVEMASTER(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "Master_LeaveMaster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Holiday Master
        [HttpGet]
        public async Task<IActionResult> GETHOLIDAY()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @" SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                                SELECT d.*, c.CompanyName, B.BranchName 
                                FROM Master_HolidayMaster d WITH (NOLOCK)
                                LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON d.BranchID = B.BranchID
                                INNER JOIN CompanyMaster c WITH (NOLOCK) ON d.CompanyID = c.CompanyID
                                WHERE
                                    d.CreatedByUId = @userId
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = d.CreatedByUId AND CreatedUserID = @userId)
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = d.CompanyID AND UserID = @userId)
                                ORDER BY d.HolidayID DESC
                                OPTION (RECOMPILE);";
                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETHOLIDAYBYID(int id)
        {
            try
            {
                string query = "SELECT * FROM Master_Holidaymaster WHERE HolidayID = @HolidayID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@HolidayID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> INSERTHOLIDAY([FromBody] HolidayMasterModel data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedDate = DateTime.Now;
                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.UpdatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;

                string query;
                if (data.HolidayID == 0)
                {
                    data.HolidayID = 0;
                    query = generator.GenerateInsertQuery(data, "Master_Holidaymaster", "HolidayID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_Holidaymaster", "HolidayID", data.HolidayID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Holiday saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEHOLIDAY(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "Master_Holidaymaster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Shift Group Master
        [HttpGet]
        public async Task<IActionResult> GetShiftGroupList()
        {
            try
            {
                string query = @"
                    SELECT sg.*, s.ShiftName 
                    FROM Master_ShiftGroupDetailMaster sg
                    LEFT JOIN Master_ShiftMaster s ON sg.ShiftID = s.ShiftID
                    ORDER BY sg.ShiftGroupID DESC";
                var data = await ExecuteReaderAsync(query);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveShiftGroup([FromBody] ShiftGroupModel data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedByUId = userId.ToString();
                data.CreatedByUName = userName;
                data.CreatedDate = DateTime.Now;
                data.UpdatedByUId = userId.ToString();
                data.UpdatedByUName = userName;
                data.UpdatedDate = DateTime.Now;

                string query;
                if (string.IsNullOrEmpty(data.ShiftGroupID?.ToString()) || data.ShiftGroupID == "0")
                {
                    data.ShiftGroupID = null;
                    query = generator.GenerateInsertQuery(data, "Master_ShiftGroupDetailMaster", "ShiftGroupID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_ShiftGroupDetailMaster", "ShiftGroupID", data.ShiftGroupID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Shift group saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }


        public async Task<IActionResult> DeleteShiftGroup(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "Master_ShiftGroupDetailMaster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Shift Roster
        [HttpGet]
        public async Task<IActionResult> GETSHIFTROSTER()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                string query = @"SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                                SELECT sr.*, u.FullName, B.BranchName, s.ShiftName, cm.CompanyName 
                                FROM Master_ShiftRoster sr WITH (NOLOCK)
                                LEFT JOIN Users u WITH (NOLOCK) ON sr.UserID = u.UserID
                                LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON sr.BranchID = B.BranchID
                                LEFT JOIN Master_ShiftMaster s WITH (NOLOCK) ON sr.ShiftID = s.ShiftID
                                LEFT JOIN CompanyMaster cm WITH (NOLOCK) ON u.CompanyID = cm.CompanyID
                                WHERE
                                    cm.CreatedByUId = @userId
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = cm.CreatedByUId AND CreatedUserID = @userId)
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = cm.CompanyID AND UserID = @userId)
                                ORDER BY sr.RosterDate DESC
                                OPTION (RECOMPILE);";

                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETSHIFTROSTERBYID(int id)
        {
            try
            {
                string query = "SELECT * FROM Master_ShiftRoster WHERE ID = @ID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@ID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> SAVESHIFTROSTER([FromBody] ShiftRosterModel data)
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");

            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var userName = User.FindFirstValue(ClaimTypes.Name);

            try
            {
                await using SqlConnection con = new SqlConnection(connectionString);
                await con.OpenAsync();

                using SqlTransaction tran = con.BeginTransaction();

                try
                {
                    // =====================================================
                    // GET SHIFT TIME FROM SHIFT MASTER
                    // =====================================================

                    string shiftQuery = @"
                                            SELECT StartTime, EndTime
                                            FROM Master_ShiftMaster
                                            WHERE ShiftID = @ShiftID AND IsActive = 1";

                    using (SqlCommand shiftCmd = new SqlCommand(shiftQuery, con, tran))
                    {
                        shiftCmd.Parameters.AddWithValue("@ShiftID", data.ShiftID);

                        using (SqlDataReader reader = await shiftCmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                data.InTime = reader["StartTime"]?.ToString();
                                data.OutTime = reader["EndTime"]?.ToString();
                            }
                        }
                    }

                    // =====================================================
                    // CHECK IF RECORD EXISTS FOR SAME DATE
                    // =====================================================

                    string checkDate = @"
                                        SELECT ID FROM Master_ShiftRoster
                                        WHERE UserID = @UserID
                                        AND RosterDate = @RosterDate
                                        AND IsActive = '1'";

                    int existingId = 0;

                    using (SqlCommand cmd = new SqlCommand(checkDate, con, tran))
                    {
                        cmd.Parameters.AddWithValue("@UserID", data.UserID);
                        cmd.Parameters.AddWithValue("@RosterDate", data.RosterDate);

                        var result = await cmd.ExecuteScalarAsync();

                        if (result != null)
                            existingId = Convert.ToInt32(result);
                    }

                    // =====================================================
                    // INSERT OR UPDATE
                    // =====================================================

                    Genrate_Query generator = new Genrate_Query();

                    string query;
                    bool isInsert = false;

                    if (existingId > 0)
                    {
                        // UPDATE
                        data.ID = existingId.ToString();
                        data.UpdatedDate = DateTime.Now;
                        data.UpdatedByUId = userId;
                        data.UpdatedByUName = userName;

                        query = generator.GenerateUpdateQuery(
                            data,
                            "Master_ShiftRoster",
                            "ID",
                            data.ID,
                            ""
                        );
                    }
                    else
                    {
                        // INSERT
                        isInsert = true;

                        data.CreatedDate = DateTime.Now;
                        data.CreatedByUId = userId;
                        data.CreatedByUName = userName;

                        data.UpdatedDate = DateTime.Now;
                        data.UpdatedByUId = userId;
                        data.UpdatedByUName = userName;

                        query = generator.GenerateInsertQuery(
                            data,
                            "Master_ShiftRoster",
                            "ID"
                        );
                    }

                    using (SqlCommand cmd = new SqlCommand(query, con, tran))
                    {
                        await cmd.ExecuteNonQueryAsync();
                    }

                    tran.Commit();

                    return Json(new
                    {
                        Success = true,
                        Message = isInsert ? "Inserted successfully." : "Updated successfully."
                    });
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        [HttpPost]
        public async Task<IActionResult> CARRYFORWARD(int userId, int newMonth, int newYear)

        {

            string connectionString = _configuration.GetConnectionString("ErpConnection");

            var loginUserId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var loginUserName = User.FindFirstValue(ClaimTypes.Name);

            try

            {

                await using SqlConnection con = new SqlConnection(connectionString);

                await con.OpenAsync();

                using SqlTransaction tran = con.BeginTransaction();

                try

                {

                    // =====================================================

                    // 1️⃣ ARCHIVE ALL ACTIVE DATA TO DUMMY TABLE

                    // =====================================================

                    string insertHistory = @"
             INSERT INTO Master_CShiftRoster
             (
                 CompanyID, UserID, ShiftID, RosterDate,
                 RosterMonth, RosterYear, WeekNumber,
                 DayType, IsChanged, ChangedBy,
                 ChangeReason, IsActive,
                 CreatedDate, CreatedByUId, CreatedByUName,
                 UpdatedDate, InTime, OutTime,
                 UpdatedByUId, UpdatedByUName
             )
             SELECT
                 CompanyID, UserID, ShiftID, RosterDate,
                 RosterMonth, RosterYear, WeekNumber,
                 DayType, IsChanged, ChangedBy,
                 ChangeReason, IsActive,
                 CreatedDate, CreatedByUId, CreatedByUName,
                 ISNULL(UpdatedDate, GETDATE()),
                 InTime, OutTime,
                 UpdatedByUId, UpdatedByUName
             FROM Master_ShiftRoster
             WHERE UserID = @UserID 
             AND IsActive = '1'";

                    using (SqlCommand cmd = new SqlCommand(insertHistory, con, tran))

                    {

                        cmd.Parameters.AddWithValue("@UserID", userId);

                        await cmd.ExecuteNonQueryAsync();

                    }

                    // =====================================================

                    // 2️⃣ DELETE CHANGED ROWS (IsChanged = 'Y')

                    // =====================================================

                    string deleteChanged = @"

         DELETE FROM Master_ShiftRoster

         WHERE UserID = @UserID

         AND IsActive = '1'

         AND ISNULL(IsChanged,'NO') = 'Y'";

                    using (SqlCommand cmd = new SqlCommand(deleteChanged, con, tran))

                    {

                        cmd.Parameters.AddWithValue("@UserID", userId);

                        await cmd.ExecuteNonQueryAsync();

                    }

                    // =====================================================

                    // 3️⃣ UPDATE REMAINING ROWS WITH NEW MONTH/YEAR

                    // =====================================================

                    string updateMonth = @"

                    UPDATE Master_ShiftRoster

                     SET 

                         RosterMonth = @NewMonth,

                         RosterYear = @NewYear,
 
                         -- ✅ Update RosterDate Month & Year but keep same Day

                         RosterDate = 

                             CASE 

                                 WHEN DAY(RosterDate) > DAY(EOMONTH(DATEFROMPARTS(@NewYear, @NewMonth, 1)))

                                 THEN EOMONTH(DATEFROMPARTS(@NewYear, @NewMonth, 1))

                                 ELSE DATEFROMPARTS(@NewYear, @NewMonth, DAY(RosterDate))

                             END,
 
                         UpdatedDate = GETDATE(),

                         UpdatedByUId = @LoginUserId,

                         UpdatedByUName = @LoginUserName

                     WHERE UserID = @UserID

                     AND IsActive = '1'";

                    using (SqlCommand cmd = new SqlCommand(updateMonth, con, tran))

                    {

                        cmd.Parameters.AddWithValue("@NewMonth", newMonth);

                        cmd.Parameters.AddWithValue("@NewYear", newYear);

                        cmd.Parameters.AddWithValue("@UserID", userId);

                        cmd.Parameters.AddWithValue("@LoginUserId", loginUserId);

                        cmd.Parameters.AddWithValue("@LoginUserName", loginUserName);

                        await cmd.ExecuteNonQueryAsync();

                    }

                    tran.Commit();

                    return Json(new

                    {

                        Success = true,

                        Message = "Carry forward completed successfully."

                    });

                }

                catch

                {

                    tran.Rollback();

                    throw;

                }

            }

            catch (Exception ex)

            {

                return StatusCode(500, ex.Message);

            }

        }
        public async Task<IActionResult> DELETESHIFTROSTER(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "Master_ShiftRoster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Asset Master
        [HttpGet]
        public async Task<IActionResult> GETASSET()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @"SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                                SELECT T0.*, C.CompanyName, B.BranchName 
                                FROM Master_Asset T0 WITH (NOLOCK)
                                LEFT JOIN CompanyMaster C WITH (NOLOCK) ON T0.CompanyID = C.CompanyID
                                LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON T0.BranchID = B.BranchID
                                WHERE
                                    T0.CreatedByUId = @userId
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = T0.CreatedByUId AND CreatedUserID = @userId)
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = T0.CompanyID AND UserID = @userId)
                                ORDER BY T0.AssetID DESC
                                OPTION (RECOMPILE);";
                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);
                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETASSETBYCOMPANY(int companyId)
        {

            try
            {
                string query = "SELECT * FROM Master_Asset  WHERE CompanyID = @CompanyID;";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@CompanyID", companyId } });
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETASSETBYID(int id)
        {
            try
            {
                string query = "SELECT * FROM Master_Asset WHERE AssetID = @AssetID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@AssetID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> INSERTASSET([FromBody] Master_Asset data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                // Format dates
                if (!string.IsNullOrEmpty(data.PurchaseDate))
                {
                    if (DateTime.TryParse(data.PurchaseDate, out DateTime purchaseDate))
                        data.PurchaseDate = purchaseDate.ToString("yyyy-MM-dd");
                }

                if (!string.IsNullOrEmpty(data.WarrantyExpiryDate))
                {
                    if (DateTime.TryParse(data.WarrantyExpiryDate, out DateTime warrantyDate))
                        data.WarrantyExpiryDate = warrantyDate.ToString("yyyy-MM-dd");
                }

                data.CreatedDate = DateTime.Now;
                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.UpdatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;

                string query;
                if (data.AssetID == 0)
                {
                    data.AssetID = 0;
                    query = generator.GenerateInsertQuery(data, "Master_Asset", "AssetID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_Asset", "AssetID", data.AssetID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Asset saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEASSET(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@MasterTableName", "Master_Asset");
                    cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                    await con.OpenAsync();

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            bool success = Convert.ToBoolean(reader["Success"]);
                            string message = reader["Message"].ToString();

                            return Json(new { success = success, message = message });
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEDEPLOYMENT(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    // 👇 Yaha correct table name daalo
                    cmd.Parameters.AddWithValue("@MasterTableName", "Master_AssetDeployment");
                    cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                    await con.OpenAsync();

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            bool success = Convert.ToBoolean(reader["Success"]);
                            string message = reader["Message"].ToString();

                            return Json(new { success = success, message = message });
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Category Master
        [HttpGet]
        public async Task<IActionResult> GETECATEGORY()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                string query = @"SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                                SELECT c.*, U.FullName AS EmpName, CM.CompanyName, B.BranchName 
                                FROM Master_CategoryMaster c WITH (NOLOCK)
                                LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON c.BranchID = B.BranchID
                                LEFT JOIN Users U WITH (NOLOCK) ON c.UserID = U.UserID
                                LEFT JOIN CompanyMaster CM WITH (NOLOCK) ON c.CompanyID = CM.CompanyID
                                WHERE
                                    c.CreatedByUId = @userId
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = c.CreatedByUId AND CreatedUserID = @userId)
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = c.CompanyID AND UserID = @userId)
                                ORDER BY c.CategoryID DESC
                                OPTION (RECOMPILE);";

                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> INSERTCATEGORY([FromBody] CategoryMaster data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedDate = DateTime.Now;
                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.UpdatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;

                string query;
                if (data.CategoryID == 0)
                {
                    data.CategoryID = null;
                    query = generator.GenerateInsertQuery(data, "Master_CategoryMaster", "CategoryID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_CategoryMaster", "CategoryID", data.CategoryID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Category saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETECATEGORY(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@MasterTableName", "Master_CategoryMaster");
                    cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                    await con.OpenAsync();

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            bool success = Convert.ToBoolean(reader["Success"]);
                            string message = reader["Message"].ToString();

                            return Json(new { success = success, message = message });
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Skill Performance
        [HttpGet]
        public async Task<IActionResult> GETSkillPerformance()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @"   SELECT s.*, u1.FullName AS AssessedBy,B.BranchName,u2.FullName AS FullName,C.CompanyName AS Company,fy.FYCode
                                    FROM Master_ESkillPerformance s
                                    LEFT JOIN Master_BranchMaster B ON s.BranchID = B.BranchID
                                    LEFT JOIN Users u1 ON s.AssessedByUserID = u1.UserID
                                    LEFT JOIN Users u2 ON s.UserID = u2.UserID
                                    LEFT JOIN CompanyMaster C ON s.CompanyID = C.CompanyID
                                    LEFT JOIN Master_FinYear fy ON fy.FYID = s.ReviewPeriod
                                    WHERE  C.CreatedByUId = @userId
                                        OR C.CreatedByUId IN
                                        (
                                            SELECT UserID FROM Users WHERE CreatedUserID = @userId
                                        )
                                        OR C.CompanyID IN
                                        (
                                            SELECT CompanyID FROM Users WHERE UserID = @userId
                                        )
                                        OR C.CompanyID IN
                                        (
                                            SELECT CompanyID FROM CompanyMaster WHERE CreatedByUId = @userId
                                        )
                                        ORDER BY s.SkillPID DESC; ";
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
        [HttpPost]
        public async Task<IActionResult> INSERTSKILLPERFORMANCE([FromBody] ESkillPerformance data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var companyId = GetCompanyId();
                var generator = new Genrate_Query();

                data.CreatedDate = DateTime.Now;
                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.UpdatedDate = DateTime.Now;
                data.AssessmentDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.AssessedByUserID = userId;
                data.UpdatedByUName = userName;

                string query;
                if (data.SkillPID == 0)
                {
                    data.SkillPID = 0;
                    query = generator.GenerateInsertQuery(data, "Master_ESkillPerformance", "SkillPID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_ESkillPerformance", "SkillPID", data.SkillPID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Skill performance saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETESKILLPERFORMANCE(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@MasterTableName", "Master_ESkillPerformance");
                    cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                    await con.OpenAsync();

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            bool success = Convert.ToBoolean(reader["Success"]);
                            string message = reader["Message"].ToString();

                            return Json(new { success = success, message = message });
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Financial Year/Quarter
        [HttpGet]
        public async Task<IActionResult> GetFinancialQuarters()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                string query = @"SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                SELECT F.*, C.CompanyName, B.BranchName 
                FROM Master_FinYear F WITH (NOLOCK)
                LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON F.BranchID = B.BranchID
                LEFT JOIN CompanyMaster C WITH (NOLOCK) ON F.CompanyID = C.CompanyID
                WHERE
                    C.CreatedByUId = @userId
                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = C.CreatedByUId AND CreatedUserID = @userId)
                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = C.CompanyID AND UserID = @userId)
                    OR EXISTS (SELECT 1 FROM CompanyMaster WITH (NOLOCK) WHERE CompanyID = C.CompanyID AND CreatedByUId = @userId)
                ORDER BY F.FYID DESC
                OPTION (RECOMPILE);";

                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetFinancialId(int id)
        {
            try
            {
                string query = "SELECT * FROM Master_FinYear WHERE FYID = @FYID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@FYID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetReviewYears()
        {
            try
            {
                string query = "SELECT DISTINCT [Year] FROM Master_FinYear WHERE Year IS NOT NULL ORDER BY Year DESC";
                var data = await ExecuteReaderAsync(query);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GetReviewYearsC(int companyId)
        {
            try
            {
                string query = "SELECT DISTINCT [Year] FROM Master_FinYear WHERE [Year] IS NOT NULL and CompanyID=@companyId ORDER BY Year DESC";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@CompanyID", companyId } });
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetQuartersByYear(string year)
        {
            try
            {
                string query = "SELECT * FROM Master_FinYear WHERE [Year] = @Year";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@Year", year } });
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> CREATEQUARTER([FromBody] List<FinancialYear> dataList)
        {
            try
            {
                var userId = GetCurrentUserId().ToString();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                foreach (var data in dataList)
                {
                    data.CreatedDate = DateTime.Now;
                    data.CretedByUId = userId;
                    data.CretedByUName = userName;
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    string query;
                    if (string.IsNullOrEmpty(data.FYID?.ToString()) || data.FYID == "0")
                    {
                        data.FYID = null;
                        query = generator.GenerateInsertQuery(data, "Master_FinYear", "FYID");
                    }
                    else
                    {
                        query = generator.GenerateUpdateQuery(data, "Master_FinYear", "FYID", data.FYID.ToString(), "");
                    }

                    await ExecuteNonQueryAsync(query);
                }

                return Json(new { Success = true, Message = "Financial years saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEFQUARTER(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@MasterTableName", "Master_FinYear");
                    cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                    await con.OpenAsync();

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            bool success = Convert.ToBoolean(reader["Success"]);
                            string message = reader["Message"].ToString();

                            return Json(new { success = success, message = message });
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEALLQUARTER([FromBody] List<int> ids)
        {
            try
            {
                foreach (var id in ids)
                {
                    string query = "DELETE FROM Master_FinYear WHERE FYID = @FYID";
                    await ExecuteNonQueryAsync(query, new Dictionary<string, object> { { "@FYID", id } });
                }
                return Json(new { Success = true, Message = "Selected quarters deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        #endregion
        #region Salary Components
        [HttpGet]
        public async Task<IActionResult> GETSALARYCOMPONENT()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                string query = @"SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                                SELECT s.*, c.CompanyName, B.BranchName 
                                FROM SalaryComponents s WITH (NOLOCK)
                                LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON s.BranchID = B.BranchID
                                LEFT JOIN CompanyMaster c WITH (NOLOCK) ON s.CompanyID = c.CompanyID
                                WHERE
                                    c.CreatedByUId = @userId
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = c.CreatedByUId AND CreatedUserID = @userId)
                                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = c.CompanyID AND UserID = @userId)
                                ORDER BY s.SalaryComponentId DESC
                                OPTION (RECOMPILE);";

                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> INSERTSALARYCOMPONENT([FromBody] List<SalaryComponent> dataList)
        {
            try
            {
                var userId = GetCurrentUserId().ToString();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                foreach (var data in dataList)
                {
                    data.CreatedDate = DateTime.Now;
                    data.CreatedByUId = userId;
                    data.CreatedByUName = userName;
                    data.UpdatedDate = DateTime.Now;
                    data.UpdatedByUId = userId;
                    data.UpdatedByUName = userName;

                    string query;
                    if (string.IsNullOrEmpty(data.SalaryComponentId?.ToString()) || data.SalaryComponentId == "0")
                    {
                        data.SalaryComponentId = null;
                        query = generator.GenerateInsertQuery(data, "SalaryComponents", "SalaryComponentId");
                    }
                    else
                    {
                        query = generator.GenerateUpdateQuery(data, "SalaryComponents", "SalaryComponentId", data.SalaryComponentId.ToString(), "");
                    }

                    await ExecuteNonQueryAsync(query);
                }

                return Json(new { Success = true, Message = "Salary components saved successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETESALARYCOMPONENT(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@MasterTableName", "SalaryComponents");
                    cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                    await con.OpenAsync();

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            bool success = Convert.ToBoolean(reader["Success"]);
                            string message = reader["Message"].ToString();

                            return Json(new { success = success, message = message });
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Salary Notifications
        public async Task<IActionResult> CREATESALARY([FromBody] SaleryNotification data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.CreatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;
                data.UpdatedDate = DateTime.Now;

                string query;
                if (data.ID == 0)
                {
                    data.ID = 0;
                    query = generator.GenerateInsertQuery(data, "SalaryNotification", "ID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "SalaryNotification", "ID", data.ID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Salary Notification saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETSALARYNOTIFICATIONS(string CompanyID)
        {
            try
            {
                string query = @"SELECT sn.*, u.Email, u.FullName,u.WorkHrs
                         FROM SalaryNotification sn
                         LEFT JOIN Users u ON sn.UserID = u.UserID 
                         WHERE sn.CompanyID = @CompanyID
                         ORDER BY sn.ID DESC";

                var parameters = new Dictionary<string, object> { { "@CompanyID", CompanyID } };

                var data = await ExecuteReaderAsync(query, parameters);

                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETSALARYNOTIFICATIONSVIEW(int Month, int Year)
        {
            try
            {
                var userId = GetCurrentUserId();
                int companyId = int.Parse(User.FindFirstValue("CompanyID"));
                // Step 1: Get Payroll Type
                string payrollTypeQuery = @"SELECT EPayrollType FROM Users WHERE UserID = @userId";

                var payrollTypeResult = await ExecuteScalarAsync(
                    payrollTypeQuery,
                    new Dictionary<string, object>
                    {
                { "@userId", userId }
                    });

                string payrollType = payrollTypeResult?.ToString();

                string query;

                // Step 2: Query based on Payroll Type
                if (payrollType == "NC")
                {
                    query = @"
                   SELECT s.*, u.MobileNo,u.UserCode,
	                 u.Designation,u.FullName
                 FROM SalaryNotification s
                 LEFT JOIN Users u 
                     ON s.UserID = u.UserID
                 WHERE s.UserID = @userId and s.CompanyID=@companyId AND s.Months= @Month  AND s.Year=@Year";
                }
                else
                {
                    query = @"SELECT 
                            p.*,
                            u.MobileNo,
                            d.DepartmentName,
                            pp.Month,
                            pp.Year
                            FROM Payroll_EmployeePayroll p
                            INNER JOIN Payroll_Processing pp  ON p.PayrollId = pp.PayrollId
                            LEFT JOIN Users u  ON p.UserID = u.UserID
                            LEFT JOIN Master_DepartmentMaster d ON p.DepartmentID = d.DepartmentID
                            WHERE p.UserID = @userId AND pp.Year = @Year             
                             AND pp.Month = @Month  AND pp.CompanyID = @companyId";
                }

                // Step 3: Parameters
                var parameters = new Dictionary<string, object>
        {
            { "@userId", userId },
            { "@Year", Year },
            { "@Month", Month },
            { "@companyId", (object)companyId ?? DBNull.Value }
        };

                // Step 4: Execute
                var data = await ExecuteReaderAsync(query, parameters);

                return Json(new
                {
                    Success = true,
                    UserPayrollType = payrollType,
                    Data = data,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }
        [HttpPost]
        public async Task<IActionResult> UPDATESALARYSTATUS([FromBody] SalaryStatusUpdate data)
        {
            try
            {
                string query = "";

                if (data.EmployeePayrollId.HasValue) // C Type
                {
                    query = @"UPDATE Payroll_EmployeePayroll
                      SET EmployeeStatus = @Status,
                          Remarks = @Remark
                      WHERE EmployeePayrollId = @ID";
                }
                else // NC Type
                {
                    query = @"UPDATE SalaryNotification
                      SET Status = @Status,
                          Remark = @Remark
                      WHERE ID = @ID";
                }

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    // Common mapping
                    cmd.Parameters.AddWithValue("@Status", data.EmployeeStatus ?? data.Status);
                    cmd.Parameters.AddWithValue("@Remark", data.Remarks ?? data.Remark ?? "");
                    cmd.Parameters.AddWithValue("@ID", data.EmployeePayrollId ?? data.ID);

                    await con.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }

                return Json(new { success = true, message = "Status updated successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETESALARY(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "SalaryNotification");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "Data deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Department Shift
        [HttpGet]
        public async Task<IActionResult> GETDEPARTMENTSHIFT()
        {
            try
            {
                string query = @"
                    SELECT ds.*, c.CompanyName, d.DepartmentName, s.ShiftName 
                    FROM Master_DepartmentShift ds
                    INNER JOIN CompanyMaster c ON ds.CompanyID = c.CompanyID
                    INNER JOIN Master_DepartmentMaster d ON ds.DepartmentID = d.DepartmentID
                    LEFT JOIN Master_ShiftMaster s ON ds.ShiftID = s.ShiftID
                    ORDER BY ds.DepartmentShiftID DESC";
                var data = await ExecuteReaderAsync(query);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETDEPARTMENTSHIFTBYID(int id)
        {
            try
            {
                string query = "SELECT * FROM Master_DepartmentShift WHERE DepartmentShiftID = @ID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@ID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> SAVEDEPARTMENTSHIFT([FromBody] DepartmentShiftModel data)
        {
            try
            {
                var userId = GetCurrentUserId().ToString();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedDate = DateTime.Now;
                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.UpdatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;

                string query;
                if (string.IsNullOrEmpty(data.DepartmentShiftID?.ToString()) || data.DepartmentShiftID == "0")
                {
                    data.DepartmentShiftID = null;
                    query = generator.GenerateInsertQuery(data, "Master_DepartmentShift", "DepartmentShiftID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_DepartmentShift", "DepartmentShiftID", data.DepartmentShiftID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Department shift saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEDEPARTMENTSHIFT(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@MasterTableName", "Master_DepartmentShift");
                    cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                    await con.OpenAsync();

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            bool success = Convert.ToBoolean(reader["Success"]);
                            string message = reader["Message"].ToString();

                            return Json(new { success = success, message = message });
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Attendance/Profile Methods
        [HttpPost]
        public async Task<IActionResult> GETPROFILE()
        {
            try
            {
                var userId = GetCurrentUserId();
                var companyId = GetCompanyId();

                string query = @"
                    SELECT u.*, r.RosterDate, r.RosterMonth, r.RosterYear, 
                           r.WeekNumber, d.DepartmentName, r.DayType, s.ShiftName
                    FROM Users u
                    LEFT JOIN Master_ShiftRoster r ON u.UserID = r.UserID AND r.IsActive = 1
                    LEFT JOIN Master_ShiftMaster s ON r.ShiftID = s.ShiftID
                    LEFT JOIN Master_DepartmentMaster d ON u.DepartmentID = d.DepartmentID
                    WHERE u.UserID = @UserID AND u.CompanyID = @CompanyID";

                var parameters = new Dictionary<string, object>
                {
                    { "@UserID", userId },
                    { "@CompanyID", companyId }
                };

                var data = await ExecuteReaderAsync(query, parameters);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETUSERSImage()
        {
            try
            {
                var userId = GetCurrentUserId();

                string query = @"
                    SELECT u.UserID, a.UserImage
                    FROM Users u
                    OUTER APPLY (
                        SELECT TOP 1 UserImage
                        FROM Attachment a
                        WHERE a.UserID = u.UserID
                        ORDER BY a.CreatedDate DESC
                    ) a
                    WHERE u.UserID = @userId";

                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@userId", userId } });
                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message, Error = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETCOMPANYFORUSER()
        {
            try
            {
                var userId = GetCurrentUserId();

                string query = @"
                    SELECT u.UserID, u.FullName, u.CompanyID, c.CompanyName,
                           sa.ShiftIDs, sa.ShiftNames
                    FROM Users u
                    JOIN CompanyMaster c ON c.CompanyID = u.CompanyID
                    OUTER APPLY (
                        SELECT STRING_AGG(TRY_CAST(s.value AS INT), ',') AS ShiftIDs,
                               STRING_AGG(sm.ShiftName, ', ') AS ShiftNames
                        FROM STRING_SPLIT(u.ShiftID, ',') s
                        LEFT JOIN Master_ShiftMaster sm ON sm.ShiftID = TRY_CAST(s.value AS INT)
                    ) sa
                    WHERE u.UserID = @UserID";

                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@UserID", userId } });
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETEMPLOYEES()
        {
            try
            {
                string query = "SELECT * from Users";
                var data = await ExecuteReaderAsync(query);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETALLCOMPANIES()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                var query = @"SELECT C.*,A.AttachmentId,A.Image,A.CreatedDate FROM CompanyMaster C
                            OUTER APPLY (SELECT TOP 1 * FROM Attachment A WHERE A.CompanyID = C.CompanyID
                                  AND A.OBJType = 'COMP'ORDER BY A.CreatedDate DESC ) A
                            WHERE C.CreatedByUId = @userId
                                OR C.CreatedByUId IN (
                                    SELECT UserID FROM Users
                                    WHERE CreatedUserID = @userId
                                )
                                OR C.CompanyID IN
                                (
                                    SELECT CompanyID
                                    FROM Users
                                    WHERE UserID = @userId
                                );";
                var parameters = new Dictionary<string, object> { { "userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        #endregion
        #region Bank Master
        public async Task<IActionResult> SAVEBANKDETAILS([FromBody] BankMasterModel data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.CreatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;
                data.UpdatedDate = DateTime.Now;

                string query;
                if (data.BankId == 0)
                {
                    data.BankId = null;
                    query = generator.GenerateInsertQuery(data, "Master_EBankDetails", "BankId");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_EBankDetails", "BankId", data.BankId.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Bank saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETBANKDETAILS()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                string query = @"
        SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
        
        SELECT T0.*, T1.FullName AS UserName, C.CompanyName, B.BranchName AS CompanyBranch 
        FROM Master_EBankDetails T0 WITH (NOLOCK)
        LEFT JOIN Users T1 WITH (NOLOCK) ON T1.UserID = T0.UserID
        LEFT JOIN CompanyMaster C WITH (NOLOCK) ON T0.CompanyID = C.CompanyID
        LEFT JOIN Master_BranchMaster B WITH (NOLOCK) ON T0.BranchID = B.BranchID
        WHERE
            T0.CreatedByUId = @userId
            OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = T0.CreatedByUId AND CreatedUserID = @userId)
            OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = T0.CompanyID AND UserID = @userId)
            OR EXISTS (SELECT 1 FROM CompanyMaster WITH (NOLOCK) WHERE CompanyID = T0.CompanyID AND CreatedByUId = @userId)
        ORDER BY T0.BankId DESC
        OPTION (RECOMPILE);";

                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Original response format - unchanged
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEBANKDETAILS(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "Master_EBankDetails");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Branch Master
        public async Task<IActionResult> SAVEBRANCH([FromBody] BranchMaster data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedByUId = userId;
                data.CreatedByUName = userName;
                data.CreatedDate = DateTime.Now;
                data.UpdatedByUId = userId;
                data.UpdatedByUName = userName;
                data.UpdatedDate = DateTime.Now;

                string query;
                if (data.BranchID == "0")
                {
                    data.BranchID = null;
                    query = generator.GenerateInsertQuery(data, "Master_BranchMaster", "BranchID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Master_BranchMaster", "BranchID", data.BranchID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Bank saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETBRANCH()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                string query = @"
        SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
        
        SELECT b.*, c.CompanyName
        FROM Master_BranchMaster b WITH (NOLOCK)
        LEFT JOIN CompanyMaster c WITH (NOLOCK) ON b.CompanyID = c.CompanyID
        WHERE
            b.CreatedByUId = @userId
            OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = b.CreatedByUId AND CreatedUserID = @userId)
            OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = b.CompanyID AND UserID = @userId)
            OR EXISTS (SELECT 1 FROM CompanyMaster WITH (NOLOCK) WHERE CompanyID = b.CompanyID AND CreatedByUId = @userId)
        ORDER BY b.BranchID DESC
        OPTION (RECOMPILE);";

                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var results = await ExecuteReaderAsync(query, parameters);

                // Same response format as GETBANKDETAILS - direct array
                return Json(results);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETBRANCHFORCOMPANY(int companyId)
        {
            try
            {
                string query = @"SELECT * 
                   FROM Master_BranchMaster 
                   WHERE CompanyID = @companyId";

                var data = await ExecuteReaderAsync(query, new Dictionary<string, object>
                  {
                      { "@companyId", companyId }
                  });

                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETBRANCHBYID(int id)
        {
            try
            {
                string query = "SELECT * FROM Master_BranchMaster WHERE BranchID = @ID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@ID", id } });
                return Json(data.FirstOrDefault());
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEBRANCH(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "Master_BranchMaster");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        #region Candidate Master
        public async Task<IActionResult> SAVECANDIDATE([FromBody] CandidateData data)
        {
            try
            {
                var userId = GetCurrentUserId();
                var userName = GetCurrentUserName();
                var generator = new Genrate_Query();

                data.CreatedByUId = userId;
                data.CreatedDate = DateTime.Now;


                string query;
                if (data.CandidateID == "0")
                {
                    data.CandidateID = null;
                    query = generator.GenerateInsertQuery(data, "CandidateRegistration", "CandidateID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "CandidateRegistration", "CandidateID", data.CandidateID.ToString(), "");
                }

                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Bank saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETCANDIDATE()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @"SELECT c.*,cm.CompanyName, d.DepartmentName FROM CandidateRegistration c
                            LEFT JOIN CompanyMaster cm ON c.CompanyID = cm.CompanyID
                            LEFT JOIN Master_DepartmentMaster d ON c.DepartmentID = d.DepartmentID
                            WHERE cm.CreatedByUId = @userId
                                OR cm.CreatedByUId IN
                                (
                                    SELECT UserID FROM Users WHERE CreatedUserID = @userId
                                )
                                OR cm.CompanyID IN
                                (
                                    SELECT CompanyID FROM Users  WHERE UserID = @userId
                                )
                                OR cm.CompanyID IN
                                (
                                    SELECT CompanyID FROM CompanyMaster WHERE CreatedByUId = @userId
                                )
                                ORDER BY c.CandidateID DESC;";
                var parameters = new Dictionary<string, object> { { "userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Return wrapped response
                return Json(new
                {
                    Success = true,
                    Data = data,
                    Message = "Data retrieved successfully"
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    Success = false,
                    Data = new List<object>(),
                    Message = ex.Message
                });
            }
        }
        public async Task<IActionResult> DELETECANDIDATE(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SafeDeleteMasterRecord", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@MasterTableName", "CandidateRegistration");
                        cmd.Parameters.AddWithValue("@PrimaryKeyValue", id);

                        await con.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                bool success = Convert.ToBoolean(reader["Success"]);
                                string message = reader["Message"].ToString();

                                return Json(new { success = success, message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unexpected error occurred." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        #endregion
        public async Task<IActionResult> GETUSERBYCOMPANY(int companyId)
        {
            try
            {
                string query = @"SELECT DISTINCT U.*, D.DepartmentName FROM Users U
                                LEFT JOIN Master_DepartmentMaster D   ON U.DepartmentID = D.DepartmentID
                                OUTER APPLY STRING_SPLIT(U.LinkedCompanyID, ',') LC
                                LEFT JOIN Users U2 ON U2.CompanyID = TRY_CAST(LC.value AS INT)
                                WHERE  U.CompanyID = @CompanyID
                                    OR EXISTS ( SELECT 1 FROM STRING_SPLIT(U.LinkedCompanyID, ',') C 
                                        WHERE TRY_CAST(C.value AS INT) = @CompanyID )
                                    OR U2.CompanyID = @CompanyID; ";
                var data = await ExecuteReaderAsync(
                    query,
                    new Dictionary<string, object> { { "@CompanyID", companyId } }
                );

                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETUSERBYCOMPANYY(int companyId)
        {
            try
            {
                string query = "SELECT  U.*, D.DepartmentName FROM Users U LEFT JOIN Master_DepartmentMaster D ON U.DepartmentID = D.DepartmentID WHERE U.CompanyID = @CompanyID";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@CompanyID", companyId } });
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GET_Anniversaries()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                string query = "sp_GetDailyGreetingsAndHolidays_Detailed";
                var dataList = new List<Dictionary<string, object>>();
                string companyId = User.FindFirstValue("CompanyID");
                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);
                        cmd.Parameters.AddWithValue("@Date", DateTime.Today.ToString("yyyy-MM-dd"));

                        await using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            while (await rdr.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();
                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    string columnName = rdr.GetName(i);
                                    object value = await rdr.IsDBNullAsync(i) ? "" : rdr.GetValue(i);

                                    // Handle DateTime formatting
                                    if (value is DateTime dateValue)
                                    {
                                        // Format date fields appropriately
                                        if (columnName.ToLower().Contains("date"))
                                            row[columnName] = dateValue.ToString("dd/MM/yyyy");
                                        else if (columnName.ToLower().Contains("time"))
                                            row[columnName] = dateValue.ToString("HH:mm");
                                        else
                                            row[columnName] = dateValue.ToString("dd/MM/yyyy HH:mm");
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
                // Log the exception if you have logging configured
                // _logger.LogError(ex, "Error in GET_MisspunchReport");
                return StatusCode(500, ex.Message);
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetUserById(int userId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                string query = "SELECT UserID, Username FROM Users WHERE UserID = @UserID";

                using (var con = new SqlConnection(connectionString))
                {
                    var user = await con.QueryFirstOrDefaultAsync(query, new { UserID = userId });

                    if (user != null)
                    {
                        return Ok(new
                        {
                            Username = user.Username // ✅ FIXED
                        });
                    }

                    return NotFound(new { Message = "User not found" });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> ImportBulkAttendance([FromBody] BulkAttendanceRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!string.IsNullOrEmpty(userId))
                {
                    foreach (var item in request.attendanceData)
                    {
                        item.CreatedByUId = Convert.ToInt32(userId);
                    }
                }
                if (request == null || request.attendanceData == null || request.attendanceData.Count == 0)
                {
                    return BadRequest(new { Success = false, Message = "No attendance data provided" });
                }

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                // Serialize the attendance data to JSON string
                string attendanceJson = JsonSerializer.Serialize(new
                {
                    attendanceData = request.attendanceData
                });

                // Store all result sets
                var summaryResult = new List<Dictionary<string, object>>();
                var detailedResult = new List<Dictionary<string, object>>();
                var statusResult = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    await using (var cmd = new SqlCommand("usp_BulkInsertAttendance", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@AttendanceJSON", attendanceJson);
                        cmd.Parameters.AddWithValue("@CreatedByUId", Convert.ToInt32(userId));
                        await using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            // Result Set 1: Summary statistics
                            while (await rdr.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();
                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    object value = await rdr.IsDBNullAsync(i) ? null : rdr.GetValue(i);
                                    row[rdr.GetName(i)] = value;
                                }
                                summaryResult.Add(row);
                            }

                            // Result Set 2: Detailed records with shift information
                            if (await rdr.NextResultAsync())
                            {
                                while (await rdr.ReadAsync())
                                {
                                    var row = new Dictionary<string, object>();
                                    for (int i = 0; i < rdr.FieldCount; i++)
                                    {
                                        object value = await rdr.IsDBNullAsync(i) ? null : rdr.GetValue(i);
                                        row[rdr.GetName(i)] = value;
                                    }
                                    detailedResult.Add(row);
                                }
                            }

                            // Result Set 3: Status message (Success or Error)
                            if (await rdr.NextResultAsync())
                            {
                                while (await rdr.ReadAsync())
                                {
                                    var row = new Dictionary<string, object>();
                                    for (int i = 0; i < rdr.FieldCount; i++)
                                    {
                                        object value = await rdr.IsDBNullAsync(i) ? null : rdr.GetValue(i);
                                        row[rdr.GetName(i)] = value;
                                    }
                                    statusResult.Add(row);
                                }
                            }

                            // Result Set 4: Additional info (if any) - skip it
                        }
                    }
                }

                // Extract status and message from statusResult
                var statusRow = statusResult.FirstOrDefault();
                bool isSuccess = statusRow != null && statusRow.ContainsKey("Status") &&
                                 statusRow["Status"]?.ToString() == "Success";

                string message = statusRow?.ContainsKey("Message") == true
                    ? statusRow["Message"]?.ToString()
                    : (isSuccess ? "Attendance data processed successfully" : "Unknown error occurred");

                if (!isSuccess)
                {
                    return StatusCode(500, new
                    {
                        Success = false,
                        Message = message,
                        ErrorDetails = statusRow,
                        Summary = summaryResult,
                        ProcessedRecords = detailedResult.Count
                    });
                }

                // Get summary counts if available
                var summary = summaryResult.FirstOrDefault();
                var totalPunches = summary?.ContainsKey("TotalPunchesInserted") == true
                    ? Convert.ToInt32(summary["TotalPunchesInserted"])
                    : 0;

                return Ok(new
                {
                    Success = true,
                    Message = message,
                    TotalRecordsProcessed = request.attendanceData.Count,
                    TotalPunchesInserted = totalPunches,
                    Summary = summaryResult,
                    Details = detailedResult
                });
            }
            catch (SqlException sqlEx)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = $"Database error: {sqlEx.Message}",
                    ErrorNumber = sqlEx.Number,
                    LineNumber = sqlEx.LineNumber,
                    Procedure = sqlEx.Procedure
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = ex.Message,
                    StackTrace = ex.StackTrace
                });
            }
        }
        public JsonResult GetTeamsData()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                List<object> history = new List<object>();

                // ✅ Logged-in user = TeamLeadID
                int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

                // ✅ Current date
                DateTime currentDate = DateTime.Now.Date;

                using (SqlConnection connection = new SqlConnection(connectionString))
                using (SqlCommand command = new SqlCommand("usp_GetTeamAttendance_FromPunch", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    // ✅ Correct parameter names
                    command.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                    command.Parameters.Add("@Date", SqlDbType.Date).Value = currentDate;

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
        [HttpPost]
        [Route("Masters/ImportBulkMasterData")]
        public async Task<IActionResult> ImportBulkMasterData([FromBody] BulkMasterDataPayload payload)
        {
            try
            {
                if (payload == null)
                {
                    return Json(new { success = false, message = "Invalid payload - payload is null" });
                }

                // Convert to JSON string
                string jsonString = System.Text.Json.JsonSerializer.Serialize(payload);

                // Log for debugging
                System.Diagnostics.Debug.WriteLine("=== INCOMING PAYLOAD ===");
                System.Diagnostics.Debug.WriteLine(jsonString);
                System.Diagnostics.Debug.WriteLine("========================");

                var userName = User.FindFirstValue(ClaimTypes.Name) ?? "System";
                int userId = 1;

                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(userIdClaim))
                {
                    int.TryParse(userIdClaim, out userId);
                }

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                using (SqlConnection con = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand("usp_InsertFullCompanyData", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@JsonData", SqlDbType.NVarChar, -1).Value = jsonString;
                    cmd.Parameters.Add("@CreatedByUId", SqlDbType.Int).Value = userId;
                    cmd.Parameters.Add("@CreatedByUName", SqlDbType.NVarChar, 100).Value = userName;

                    await con.OpenAsync();

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            string status = reader["Status"]?.ToString();

                            if (status == "ERROR")
                            {
                                string errorMsg = reader["ErrorMessage"]?.ToString();
                                int errorLine = reader["ErrorLine"] != DBNull.Value ? Convert.ToInt32(reader["ErrorLine"]) : 0;

                                return Json(new
                                {
                                    success = false,
                                    message = $"SP Error at line {errorLine}: {errorMsg}"
                                });
                            }

                            var result = new
                            {
                                Status = status,
                                DepartmentsInserted = reader["DepartmentsInserted"] != DBNull.Value ? Convert.ToInt32(reader["DepartmentsInserted"]) : 0,
                                UsersInserted = reader["UsersInserted"] != DBNull.Value ? Convert.ToInt32(reader["UsersInserted"]) : 0,
                                ReportingInserted = reader["ReportingInserted"] != DBNull.Value ? Convert.ToInt32(reader["ReportingInserted"]) : 0,
                                BankInserted = reader["BankInserted"] != DBNull.Value ? Convert.ToInt32(reader["BankInserted"]) : 0
                            };

                            return Json(new { success = true, message = result });
                        }
                    }
                }

                return Json(new { success = false, message = "No result from stored procedure" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        #region Candidate
        private int CurrentUserId
        {
            get
            {
                var userIdClaim = User.FindFirst("UserID") ?? User.FindFirst(ClaimTypes.NameIdentifier);
                return userIdClaim != null ? Convert.ToInt32(userIdClaim.Value) : 0;
            }
        }
        private string CurrentUserName
        {
            get
            {
                var nameClaim = User.FindFirst("UserName") ?? User.FindFirst(ClaimTypes.Name);
                return nameClaim?.Value ?? "System";
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetSalaryComponents()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                string query = @"SELECT * FROM SalaryComponents WHERE IsActive = 1 ORDER BY PriorityOrder";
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
                return Json(new
                {
                    Success = true,
                    Data = dataList,
                    Message = "Components loaded successfully",
                    Count = dataList.Count
                });
            }

            catch (Exception ex)

            {

                return Json(new

                {

                    Success = false,

                    Message = ex.Message,

                    Data = new List<object>()

                });

            }

        }
        public async Task<IActionResult> GETCANDIDATESBYCOMPANY(int companyId)
        {
            try
            {
                string query = "  SELECT  U.*, D.DepartmentName FROM CandidateRegistration U LEFT JOIN Master_DepartmentMaster D ON U.DepartmentID = D.DepartmentID WHERE U.CompanyID = @CompanyID and U.Status='S'";
                var data = await ExecuteReaderAsync(query, new Dictionary<string, object> { { "@CompanyID", companyId } });
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETCEMAIL(int companyId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    string query = "SELECT Email FROM CompanyMaster WHERE CompanyID = @CompanyID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);
                        await conn.OpenAsync();
                        var email = await cmd.ExecuteScalarAsync();
                        return Json(new { success = true, email = email?.ToString() ?? "" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        public async Task<IActionResult> SaveCandidateSalary([FromBody] CandidateSalaryModel model)
        {
            try
            {
                if (model == null)
                    return Json(new { Success = false, Message = "Invalid data" });

                if (model.CandidateID <= 0)
                    return Json(new { Success = false, Message = "Invalid User ID" });

                if (model.GrossSalary <= 0)
                    return Json(new { Success = false, Message = "Gross salary must be greater than 0" });

                // Auto-calculate EffectiveTo as 1 year from EffectiveFrom (minus 1 day)
                if (model.EffectiveFrom.HasValue)
                {
                    model.EffectiveTo = model.EffectiveFrom.Value.AddYears(1).AddDays(-1);
                }

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    using (SqlTransaction transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                    {
                        try
                        {
                            int CSalaryId = model.CSalaryId;

                            if (model.CSalaryId == 0)
                            {
                                string insertSalaryQuery = @"
                INSERT INTO CandidateSalary 
                (
                    CandidateID,
                    GrossSalary,
                    EffectiveFrom,
                    EffectiveTo,
                    IsActive,
                    CreatedByUId,
                    CreatedByUName,
                    CreatedDate,
                    TotalDeduction,
                    TotalCTC,
                    MonthlySalary,
                    CompanyID
                )
                VALUES 
                (
                    @CandidateID,
                    @GrossSalary,
                    @EffectiveFrom,
                    @EffectiveTo,
                    @IsActive,
                    @CreatedByUId,
                    @CreatedByUName,
                    GETDATE(),
                    @TotalDeduction,
                    @TotalCTC,
                    @MonthlySalary,
                    @CompanyID
                );
                SELECT SCOPE_IDENTITY();";

                                using (SqlCommand cmd = new SqlCommand(insertSalaryQuery, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@CandidateID", model.CandidateID);
                                    cmd.Parameters.AddWithValue("@CompanyID", model.CompanyID);
                                    cmd.Parameters.AddWithValue("@GrossSalary", model.GrossSalary);
                                    cmd.Parameters.AddWithValue("@EffectiveFrom", model.EffectiveFrom ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@EffectiveTo", model.EffectiveTo ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@IsActive", model.IsActive);
                                    cmd.Parameters.AddWithValue("@CreatedByUId", CurrentUserId);
                                    cmd.Parameters.AddWithValue("@CreatedByUName", CurrentUserName);
                                    cmd.Parameters.AddWithValue("@TotalDeduction", model.TotalDeduction);
                                    cmd.Parameters.AddWithValue("@TotalCTC", model.TotalCTC);
                                    cmd.Parameters.AddWithValue("@MonthlySalary", model.MonthlySalary);

                                    var result = await cmd.ExecuteScalarAsync();
                                    CSalaryId = Convert.ToInt32(result);
                                }

                                await INSERTSALARY(conn, transaction, model, CSalaryId);
                            }
                            else
                            {
                                string updateSalaryQuery = @"
                UPDATE CandidateSalary SET
                    GrossSalary = @GrossSalary,
                    EffectiveFrom = @EffectiveFrom,
                    EffectiveTo = @EffectiveTo,
                    IsActive = @IsActive,
                    CompanyID = @CompanyID,
                    TotalDeduction = @TotalDeduction,
                    TotalCTC = @TotalCTC,
                    MonthlySalary = @MonthlySalary,
                    UpdatedByUId = @UpdatedByUId,
                    UpdatedByUName = @UpdatedByUName,
                    UpdatedDate = GETDATE()
                WHERE CSalaryId = @CSalaryId";

                                using (SqlCommand cmd = new SqlCommand(updateSalaryQuery, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@CSalaryId", model.CSalaryId);
                                    cmd.Parameters.AddWithValue("@CompanyID", model.CompanyID);
                                    cmd.Parameters.AddWithValue("@GrossSalary", model.GrossSalary);
                                    cmd.Parameters.AddWithValue("@EffectiveFrom", model.EffectiveFrom ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@EffectiveTo", model.EffectiveTo ?? (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@IsActive", model.IsActive);
                                    cmd.Parameters.AddWithValue("@TotalDeduction", model.TotalDeduction);
                                    cmd.Parameters.AddWithValue("@TotalCTC", model.TotalCTC);
                                    cmd.Parameters.AddWithValue("@MonthlySalary", model.MonthlySalary);
                                    cmd.Parameters.AddWithValue("@UpdatedByUId", CurrentUserId);
                                    cmd.Parameters.AddWithValue("@UpdatedByUName", CurrentUserName);

                                    await cmd.ExecuteNonQueryAsync();
                                }

                                await INSERTSALARY(conn, transaction, model, model.CSalaryId);

                                CSalaryId = model.CSalaryId;
                            }

                            transaction.Commit();

                            return Json(new
                            {
                                Success = true,
                                Message = "Salary saved successfully",
                                Data = CSalaryId,
                                EffectiveTo = model.EffectiveTo // Return the calculated date for reference
                            });
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            _logger.LogError(ex, "Transaction Error for CandidateID: {CandidateID}", model.CandidateID);
                            return Json(new { Success = false, Message = "Error while saving salary" });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Main Error for CandidateID: {CandidateID}", model?.CandidateID);
                return Json(new { Success = false, Message = "Unexpected error occurred" });
            }
        }
        private async Task INSERTSALARY(SqlConnection conn, SqlTransaction transaction, CandidateSalaryModel model, int CSalaryId)
        {
            if (model.SalaryComponents?.Any() != true)
                return;

            foreach (var component in model.SalaryComponents.Where(c => c.ComValueYearly > 0))
            {
                string insertComponentQuery = @"
            INSERT INTO CSalaryComponent 
            (CandidateID, SalaryComponentId, ComValueYearly, ComValueMonthly, GrossSalary, CSalaryId)
            VALUES 
            (@CandidateID, @SalaryComponentId, @ComValueYearly, @ComValueMonthly, @GrossSalary, @CSalaryId)";

                using (SqlCommand cmd = new SqlCommand(insertComponentQuery, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@CandidateID", model.CandidateID);
                    cmd.Parameters.AddWithValue("@SalaryComponentId", component.SalaryComponentId);
                    cmd.Parameters.AddWithValue("@ComValueYearly", component.ComValueYearly);
                    cmd.Parameters.AddWithValue("@ComValueMonthly", component.ComValueMonthly);
                    cmd.Parameters.AddWithValue("@GrossSalary", model.GrossSalary);
                    cmd.Parameters.AddWithValue("@CSalaryId", CSalaryId);

                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }
        [HttpGet]
        public async Task<IActionResult> GETCANDIDATESALARY(int candidateId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    string query = @" SELECT cr.CandidateID,cr.CompanyID,cr.DepartmentID,
                    cr.Designation,cr.FullName,cr.Email,cr.MobileNo,cr.Gender, cr.Location,
                    cr.Status,cs.CSalaryId,cs.GrossSalary,cs.MonthlySalary, cs.TotalCTC,
                    cs.TotalDeduction, cs.IsActive,cs.EffectiveFrom,cs.EffectiveTo,
                    csc.PESCId,csc.SalaryComponentId,csc.ComValueYearly,csc.ComValueMonthly
                    FROM CandidateRegistration cr
                    INNER JOIN CandidateSalary cs ON cr.CandidateID = cs.CandidateID
                    LEFT JOIN CSalaryComponent csc ON cs.CSalaryId = csc.CSalaryId
                    WHERE cr.CandidateID = @CandidateID
                    ORDER BY cs.CreatedDate DESC, csc.PESCId ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CandidateID", candidateId);
                        await conn.OpenAsync();

                        var components = new List<object>();
                        decimal monthlySalary = 0;
                        decimal grossSalary = 0;
                        decimal totalDeduction = 0;
                        decimal totalCTC = 0;
                        int cSalaryId = 0;
                        DateTime? effectiveFrom = null;
                        string fullName = "";
                        string designation = "";
                        string email = "";
                        string mobileNo = "";
                        string location = "";
                        string gender = "";
                        string status = "";
                        bool isActive = false;
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                if (cSalaryId == 0)
                                {
                                    cSalaryId = Convert.ToInt32(reader["CSalaryId"]);

                                    // Safe decimal conversion - handles both INT and DECIMAL
                                    monthlySalary = Convert.ToDecimal(reader["MonthlySalary"]);
                                    grossSalary = Convert.ToDecimal(reader["GrossSalary"]);
                                    totalDeduction = Convert.ToDecimal(reader["TotalDeduction"]);
                                    totalCTC = Convert.ToDecimal(reader["TotalCTC"]);
                                    isActive = Convert.ToBoolean(reader["IsActive"]);
                                    effectiveFrom = reader["EffectiveFrom"] == DBNull.Value ? null : Convert.ToDateTime(reader["EffectiveFrom"]);
                                    fullName = reader["FullName"].ToString();
                                    designation = reader["Designation"].ToString();
                                    email = reader["Email"]?.ToString() ?? "";
                                    mobileNo = reader["MobileNo"]?.ToString() ?? "";
                                    location = reader["Location"]?.ToString() ?? "";
                                    gender = reader["Gender"]?.ToString() ?? "";
                                    status = reader["Status"]?.ToString() ?? "";
                                }

                                if (reader["SalaryComponentId"] != DBNull.Value)
                                {
                                    components.Add(new
                                    {
                                        PESCId = Convert.ToInt32(reader["PESCId"]),
                                        SalaryComponentId = Convert.ToInt32(reader["SalaryComponentId"]),
                                        ComValueYearly = Convert.ToDecimal(reader["ComValueYearly"]),
                                        ComValueMonthly = Convert.ToDecimal(reader["ComValueMonthly"])
                                    });
                                }
                            }
                        }

                        return Json(new
                        {
                            success = true,
                            data = new
                            {
                                CSalaryId = cSalaryId,
                                CandidateID = candidateId,
                                FullName = fullName,
                                Designation = designation,
                                Email = email,
                                MobileNo = mobileNo,
                                Location = location,
                                Gender = gender,
                                Status = status,
                                IsActive = isActive,
                                MonthlySalary = monthlySalary,
                                GrossSalary = grossSalary,
                                TotalDeduction = totalDeduction,
                                TotalCTC = totalCTC,
                                EffectiveFrom = effectiveFrom,
                                SalaryComponents = components
                            }
                        });
                    }
                }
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
        // API endpoint to send email with attachment
        [HttpPost]
        public async Task<IActionResult> SendLetterViaEmail([FromBody] EmailRequestModel model)
        {
            try
            {
                if (string.IsNullOrEmpty(model.CandidateEmail))
                    return Json(new { success = false, message = "Candidate email is required" });

                // Convert base64 to byte array
                byte[] pdfBytes = Convert.FromBase64String(model.PdfBase64);

                // Email configuration (using your SMTP settings from appsettings.json)
                var smtpSettings = _configuration.GetSection("SmtpSettings");
                string smtpServer = smtpSettings["Server"];
                int smtpPort = int.Parse(smtpSettings["Port"]);
                string smtpUsername = smtpSettings["Username"];
                string smtpPassword = smtpSettings["Password"];
                string fromEmail = smtpSettings["FromEmail"];
                string fromName = smtpSettings["FromName"];

                using (var client = new SmtpClient(smtpServer, smtpPort))
                {
                    client.EnableSsl = true;
                    client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);

                    using (var message = new MailMessage())
                    {
                        message.From = new MailAddress(fromEmail, fromName);
                        message.To.Add(new MailAddress(model.CandidateEmail, model.CandidateName));

                        // CC/BCC to company email if provided
                        if (!string.IsNullOrEmpty(model.CompanyEmail))
                        {
                            message.Bcc.Add(new MailAddress(model.CompanyEmail, model.CompanyName));
                        }

                        message.Subject = $"{model.DocumentType} - {model.CompanyName}";
                        message.Body = GetEmailBody(model.CandidateName, model.CompanyName, model.DocumentType);
                        message.IsBodyHtml = true;

                        // Attach PDF - Use FULLY QUALIFIED NAME to avoid ambiguity
                        using (var stream = new MemoryStream(pdfBytes))
                        {
                            // 🔴 IMPORTANT: Use full namespace to avoid conflict with your Models.Attachment class
                            var attachment = new System.Net.Mail.Attachment(stream, $"{model.DocumentType}_{model.CandidateName}.pdf", "application/pdf");
                            message.Attachments.Add(attachment);

                            await client.SendMailAsync(message);
                        }
                    }
                }

                return Json(new { success = true, message = $"{model.DocumentType} sent successfully to {model.CandidateEmail}" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email");
                return Json(new { success = false, message = $"Failed to send email: {ex.Message}" });
            }
        }
        private string GetEmailBody(string candidateName, string companyName, string documentType)
        {
            string currentDate = DateTime.Now.ToString("dd/MM/yyyy");

            return $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <meta charset='UTF-8'>
                        <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                        <title>{documentType} - {companyName}</title>
                        <style>
                            body {{
                                margin: 0;
                                padding: 0;
                                font-family: 'Segoe UI', Arial, sans-serif;
                                background-color: #f4f4f4;
                                line-height: 1.6;
                            }}
                            .email-container {{
                                max-width: 650px;
                                margin: 30px auto;
                                background-color: #ffffff;
                                border-radius: 8px;
                                box-shadow: 0 2px 5px rgba(0,0,0,0.1);
                                overflow: hidden;
                            }}
                            .letter-content {{
                                padding: 40px 35px;
                                text-align: left;
                            }}
                            .company-name {{
                                font-size: 20px;
                                font-weight: bold;
                                color: #2c3e50;
                                margin-bottom: 5px;
                                text-align: left;
                            }}
                            .company-address {{
                                font-size: 14px;
                                color: #7f8c8d;
                                margin-bottom: 20px;
                                text-align: left;
                            }}
                            .date {{
                                font-size: 14px;
                                color: #555;
                                margin-bottom: 25px;
                                text-align: left;
                            }}
                            .to-section {{
                                margin-bottom: 20px;
                                text-align: left;
                            }}
                            .subject {{
                                font-weight: bold;
                                font-size: 16px;
                                margin: 25px 0 20px 0;
                                color: #2c3e50;
                                text-align: left;
                            }}
                            .salutation {{
                                margin-bottom: 15px;
                                text-align: left;
                            }}
                            .content-text {{
                                margin-bottom: 20px;
                                color: #333;
                                text-align: left;
                            }}
                            .content-text p {{
                                margin: 10px 0;
                                text-align: left;
                            }}
                            .signature {{
                                margin-top: 35px;
                                margin-bottom: 10px;
                                text-align: left;
                            }}
                            .signature-name {{
                                font-weight: bold;
                            }}
                            .footer {{
                                text-align: center;
                                padding: 20px;
                                font-size: 11px;
                                color: #95a5a6;
                                border-top: 1px solid #ecf0f1;
                                background-color: #f9f9f9;
                            }}
                            hr {{
                                border: none;
                                border-top: 1px solid #ecf0f1;
                                margin: 20px 0;
                            }}
                        </style>
                    </head>
                    <body>
                        <div class='email-container'>
                            <div class='letter-content'>
                                <div class='company-name'>{companyName}</div>
                                <div class='company-address'>Ahilyanagar, Maharashtra, India</div>
            
                                <div class='date'>Date: {currentDate}</div>
            
                                <div class='to-section'>
                                    To,<br>
                                    {candidateName}
                                </div>
            
                                <div class='subject'>Subject: {(documentType == "Offer Letter" ? "Offer of Employment" : "Appointment Letter")}</div>
            
                                <div class='salutation'>Dear {candidateName},</div>
            
                                <div class='content-text'>
                                    {(documentType == "Offer Letter" ?
                                                $"<p>We are pleased to offer you the position at <strong>{companyName}</strong>.</p>" :
                                                $"<p>We are pleased to confirm your appointment at <strong>{companyName}</strong>.</p>")}
                
                                    <p>Please find attached your {(documentType == "Offer Letter" ? "Offer Letter" : "Appointment Letter")} document with complete details about your role, compensation, benefits, and terms of employment.</p>
                
                                    <p>Kindly review the attached document thoroughly and sign the acceptance copy as a token of your acceptance.</p>
                
                                    <p>For any queries, please feel free to reach out to the HR department.</p>
                
                                    <p>We look forward to having you on our team.</p>
                                </div>
            
                                <div class='signature'>
                                    Sincerely,<br>
                                    HR Manager<br>
                                    <span class='signature-name'>{companyName}</span>
                                </div>
                            </div>
        
     
                        </div>
                    </body>
                    </html>";
        }
        #endregion
        public async Task<IActionResult> GETCOMPANYY()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = "EXEC dbo.GetCompanyDetails @userId";
                var parameters = new Dictionary<string, object> { { "@userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }

        [HttpGet]
        public ActionResult<object> GETUSERWITHDETAILS(int companyId, int month, int year)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                using (var connection = new SqlConnection(connectionString))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@CompanyID", companyId);
                    parameters.Add("@Month", month);
                    parameters.Add("@Year", year);

                    var result = connection.Query<UserRequestCount>(
                        "GET_USER_REQUEST_COUNT",
                        parameters,
                        commandType: CommandType.StoredProcedure
                    ).ToList();

                    return Json(new
                    {
                        success = true,
                        data = result,
                        totalCount = result.Count,
                        companyId = companyId,
                        month = month,
                        year = year
                    });
                }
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
        // Model class matching your stored procedure result
        public class UserRequestCount
        {
            public int UserID { get; set; }
            public string FullName { get; set; }
            public int LeaveRequests { get; set; }
            public int OutPassRequests { get; set; }
            public int TotalRequests { get; set; }
            public string CompanyName { get; set; }
        }

    }
}