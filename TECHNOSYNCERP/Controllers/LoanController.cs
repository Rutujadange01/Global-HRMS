using Dapper;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Org.BouncyCastle.Asn1.Ocsp;
using System.Data;
using System.Data.SqlClient;
using System.Security.Claims;
using System.Text.Json;
using TECHNOSYNCERP.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static TECHNOSYNCERP.Controllers.EmployeeController;

namespace TECHNOSYNCERP.Controllers
{

    public class LoanController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<LoanController> _logger;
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

        // Get Current User Info from Claims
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

        private int CurrentCompanyId
        {
            get
            {
                var companyIdClaim = User.FindFirst("CompanyID");
                return companyIdClaim != null ? Convert.ToInt32(companyIdClaim.Value) : 1;
            }
        }

       
        public LoanController(ILogger<LoanController> logger, IConfiguration configuration)
        {
            _configuration = configuration;
            _logger = logger;
        }
        [MenuAuthorize("ELR")]
        public IActionResult LoanRequest()
        {
            return View();
        }
        [MenuAuthorize("LAD")]
        public IActionResult LoanAdvances() => View();
        [MenuAuthorize("CC")]
        public IActionResult ClosureCertificate() => View();
        [MenuAuthorize("DIS")]
        public IActionResult Disbursement() => View();
        [MenuAuthorize("AW")]
        public IActionResult ApprovalWorkflow() => View();
        [MenuAuthorize("EMD")]
        public IActionResult EMIDeduction() => View();
        [MenuAuthorize("ES")]
        public IActionResult EMISchedule() => View();
        [MenuAuthorize("PT")]
        public IActionResult RepaymentTracking() => View();
        [MenuAuthorize("HL")]
        public IActionResult HistoryLog() => View();
        [MenuAuthorize("LD")]
        public IActionResult LoanDeduction() => View();
        [MenuAuthorize("ALD")]
        public IActionResult AdminLoanDeduction() => View();

        #region // Loan Advances
        public async Task<IActionResult> INSERTLoan([FromBody] LoanRequest data)
        {

            try
            {
                var userId = CurrentUserId;
                var userName = CurrentUserName;
                var generator = new Genrate_Query();
                data.CreatedDate = DateTime.Now;
                data.CreatedByUId = userId;

                data.CreatedByUName = userName;
                string query;
                if (data.Status=="Approved")
                {
                    data.ApprovedDate = DateTime.Now;
                    data.ApprovedBy = userId;
                }
                else if (data.Status=="Rejected")
                {
                    data.Rejecteddate = DateTime.Now;
                    data.ApprovedBy = userId;
                }
                if (data.LoanId == 0)

                {

                    data.LoanId = 0;

                    query = generator.GenerateInsertQuery(data, "Loan_AdvancesRequest", "LoanId");

                }

                else

                {

                    query = generator.GenerateUpdateQuery(data, "Loan_AdvancesRequest", "LoanId", data.LoanId.ToString(), "");

                }

                await ExecuteNonQueryAsync(query);

                return Json(new { Success = true, Message = "Data saved successfully." });

            }

            catch (Exception ex)

            {

                return StatusCode(500, new { Success = false, Message = ex.Message });

            }

        }
        public async Task<IActionResult> CancleLoan([FromBody] cancleLoanRequest data)
        {
            try
            {
                if (data.LoanId == null || data.LoanId == 0)
                {
                    return BadRequest(new { Success = false, Message = "Invalid LoanId" });
                }

                string query = @"
            UPDATE Loan_AdvancesRequest SET  Status = @Status,
                Remarks = @Remarks WHERE LoanId = @LoanId";

                var parameters = new Dictionary<string, object>
        {
            { "@LoanId", data.LoanId },
            { "@Status", data.Status ?? "Cancelled" }, // default if not passed
            { "@Remarks", data.Remarks ?? "" }
        };

                await ExecuteNonQueryAsync(query, parameters);

                return Json(new { Success = true, Message = "Loan cancelled successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETLOAN()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @" SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
                SELECT la.*, u.FullName, u2.FullName AS ApprovedByName, c.CompanyName 
                FROM Loan_AdvancesRequest la WITH (NOLOCK)
                LEFT JOIN Users u WITH (NOLOCK) ON la.UserID = u.UserID
                LEFT JOIN Users u2 WITH (NOLOCK) ON la.ApprovedBy = u2.UserID
                LEFT JOIN CompanyMaster c WITH (NOLOCK) ON la.CompanyID = c.CompanyID
                WHERE
                    c.CreatedByUId = @userId
                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE UserID = c.CreatedByUId AND CreatedUserID = @userId)
                    OR EXISTS (SELECT 1 FROM Users WITH (NOLOCK) WHERE CompanyID = c.CompanyID AND UserID = @userId)
                    OR EXISTS (SELECT 1 FROM CompanyMaster WITH (NOLOCK) WHERE CompanyID = c.CompanyID AND CreatedByUId = @userId)
                ORDER BY la.LoanId DESC
                OPTION (RECOMPILE);";

                var parameters = new Dictionary<string, object> { { "userId", userId } };
                var data = await ExecuteReaderAsync(query, parameters);

                // Same response format - direct array
                return Json(data);
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Number == 1222)
            {
                _logger.LogWarning(ex, "Timeout/Deadlock in GETLOAN for user {UserId}", userId);
                return StatusCode(408, new { Success = false, Message = "Request timeout, please try again." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GETLOAN failed for user {UserId}", userId);
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GETLOANE()

        {

            var userId = CurrentUserId;

            try

            {

                string query = $@"SELECT LAR.LoanId AS LoanId,LAR.UserID AS UserId,LAR.InstallmentAmount,LAR.Rejecteddate,LAR.NoOfInstallments,
                                    U.FullName AS UserName,CM.CompanyName AS CompanyName,LAR.LoanType,
                                    LAR.Amount AS RequestAmount,LAR.HRApprovedAmount,LAR.Purpose,LAR.DeductionType,
                                    LAR.RequestDate,LAR.Status AS HRStatus,LAR.Remarks,LAR.StartYear,LAR.StartMonth,
                                    LAW.ApprovalFlowID AS ApprovalFlowId,
                                    LAW.ApproverUID AS AApproverId,
                                    LAW.ApproverName AS AccountApproverName,
                                    LAW.ApprovalStatus AS AccountApprovalStatus,
                                    LAW.ApprovedAmount AS AccountApprovedAmount,
                                    LAW.ApprovalDate AS AccountApprovalDate,
                                    LAW.Comments AS AccountComments
                                    FROM dbo.Loan_AdvancesRequest LAR
                                    INNER JOIN dbo.Users U ON LAR.UserID = U.UserID
                                    INNER JOIN dbo.CompanyMaster CM ON LAR.CompanyID = CM.CompanyID
                                    LEFT JOIN dbo.Loan_ApprovalWorkflow LAW ON LAR.LoanId = LAW.LoanId
                                    WHERE LAR.UserID = @userId order by LAR.LoanId desc";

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
        public async Task<IActionResult> DELETELOAN(int id)
        {
            try
            {
                string query = "DELETE FROM Loan_AdvancesRequest WHERE LoanId = @ID";

                await using SqlConnection con =
                    new SqlConnection(_configuration.GetConnectionString("ErpConnection"));

                await using SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@ID", id);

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
        #region EMI Deduction

        [HttpGet]
        public async Task<IActionResult> EMISCHDULE()
        {
            try
            {
                var userId = CurrentUserId;

                // Call the stored procedure
                string query = "EXEC GetScheduleWithDeduction @UserID";

                var parameters = new Dictionary<string, object>
                {
                    { "@UserID", userId }
                };

                var data = await ExecuteReaderAsync(query, parameters);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        #endregion

        #region Loan Approval Workflow
        [HttpPost]
        public async Task<IActionResult> SaveApprovalWithInstallments([FromBody] CombinedApprovalData data)
        {
            try
            {
                var userId = CurrentUserId;
                var userName = CurrentUserName;
                var generator = new Genrate_Query();
                DateTime? Rejecteddate = null;
                if (data.ApprovalStatus == "Rejected")
                {
                    // Use provided rejection date or current date/time
                    Rejecteddate = data.Rejecteddate ?? DateTime.Now;
                }
                DateTime? ApprovalDate = null;
                if (data.ApprovalStatus == "Approved")
                {
                    // Use provided rejection date or current date/time
                    ApprovalDate = data.ApprovalDate ?? DateTime.Now;
                }
                // 1. Save Approval Workflow
                var approvalData = new LoanApprovalFlow
                {
                    ApprovalFlowID = data.ApprovalFlowID,
                    LoanId = data.LoanId,
                    ApprovalLevel = data.ApprovalLevel,
                    ApproverUID = userId,
                    ApproverName = userName,
                    ApprovalStatus = data.ApprovalStatus,
                    ApprovedAmount = data.ApprovedAmount,
                    ApprovalDate = ApprovalDate,
                    Rejecteddate = Rejecteddate,
                    Comments = data.Comments,
                    UserID = data.UserID,
                    CreatedDate = DateTime.Now
                };

                string approvalQuery;
                if (approvalData.ApprovalFlowID == 0)
                {
                    approvalQuery = generator.GenerateInsertQuery(approvalData, "Loan_ApprovalWorkflow", "ApprovalFlowID");
                }
                else
                {
                    approvalQuery = generator.GenerateUpdateQuery(approvalData, "Loan_ApprovalWorkflow", "ApprovalFlowID",
                        approvalData.ApprovalFlowID.ToString(), "");
                }
                await ExecuteNonQueryAsync(approvalQuery);

                // 2. Update Loan Advances Request using dynamic function
                string updateLoanQuery = await GetUpdateLoanRequestQuery(data);
                await ExecuteNonQueryAsync(updateLoanQuery);

                return Json(new { Success = true, Message = "Approval and loan request updated successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }

        // Dynamic function to generate UPDATE query based on status
        private async Task<string> GetUpdateLoanRequestQuery(CombinedApprovalData data)
        {
            var updateFields = new List<string>();
            var userID = data.UserID;
            var sanitizedComments = data.Comments?.Replace("'", "''") ?? "";

            // Add common fields
            updateFields.Add($"Status = '{data.ApprovalStatus}'");

            // Add status-specific fields
            if (data.ApprovalStatus == "Approved")
            {
                updateFields.Add($"ApprovedAmount = {data.ApprovedAmount}");
                updateFields.Add($"StartMonth = {data.StartMonth}");
                updateFields.Add($"StartYear = {data.StartYear}");
                updateFields.Add($"BalanceAmount = {data.ApprovedAmount}");
                updateFields.Add($"NoOfInstallments = {(data.NoOfInstallments.HasValue ? data.NoOfInstallments.Value.ToString() : "NULL")}");
                updateFields.Add($"InstallmentAmount = {(data.InstallmentAmount.HasValue ? data.InstallmentAmount.Value.ToString() : "NULL")}");
                updateFields.Add($"Remarks = '{sanitizedComments}'");
            }
            else if (data.ApprovalStatus == "Rejected")
            {
                updateFields.Add($"Remarks = 'Account Department - {sanitizedComments}'");
                updateFields.Add($"ApprovedAmount = 0");
                updateFields.Add($"BalanceAmount = 0");
            }
            else if (data.ApprovalStatus == "Pending")
            {
                updateFields.Add($"Remarks = '{sanitizedComments}'");
            }
            else
            {
                updateFields.Add($"Remarks = '{sanitizedComments}'");
            }

            string query = $@"
                    UPDATE Loan_AdvancesRequest
                    SET {string.Join(", ", updateFields)}
                    WHERE LoanId = {data.LoanId}
                    AND UserID = {userID}";

            // Execute the update query first
            await ExecuteNonQueryAsync(query);

            // Then call SP if Approved
            if (data.ApprovalStatus == "Approved")
            {
                string spQuery = $"EXEC dbo.[sp_GenerateEMISchedule] @LoanId = {data.LoanId}";
                await ExecuteNonQueryAsync(spQuery);
            }

            return query;
        }
        // Combined DTO
        public class CombinedApprovalData
        {
            public int ApprovalFlowID { get; set; }
            public int LoanId { get; set; }
            public int? ApprovalLevel { get; set; }
            public int? ApproverUID { get; set; }
            public string ApprovalStatus { get; set; }
            public decimal? ApprovedAmount { get; set; }
            public DateTime? ApprovalDate { get; set; }
            public string Comments { get; set; }
            public int? UserID { get; set; }
            public int? StartYear { get; set; }
            public int? StartMonth { get; set; }
            public int? NoOfInstallments { get; set; }
            public decimal? InstallmentAmount { get; set; }
            public DateTime? Rejecteddate { get; set; }
        }
        public async Task<IActionResult> GetApprovalWorkflows()
        {
            try
            {
                string query = @"SELECT * FROM Loan_ApprovalWorkflow ORDER BY ApprovalFlowID DESC;";
                var data = await ExecuteReaderAsync(query);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }

        }
        public async Task<IActionResult> DeleteApprovalWorkflow(int id)
        {
            try
            {
                string query = "DELETE FROM Loan_ApprovalWorkflow WHERE ApprovalFlowID = @ID";

                await using SqlConnection con =
                    new SqlConnection(_configuration.GetConnectionString("ErpConnection"));

                await using SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@ID", id);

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

        public async Task<IActionResult> GETLOANFLOW()
        {
            try
            {
                var companyID = CurrentCompanyId;
                string query = @"SELECT LAR.LoanId AS LoanId,LAR.UserID AS UserId,LAR.InstallmentAmount,LAR.NoOfInstallments,
                                    U.FullName AS UserName,CM.CompanyName AS CompanyName,LAR.LoanType,
                                    LAR.Amount AS RequestAmount,LAR.HRApprovedAmount,LAR.Purpose,LAR.DeductionType,
                                    LAR.RequestDate,LAR.Status AS HRStatus,LAR.Remarks,LAR.StartYear,LAR.StartMonth,
                                    LAW.ApprovalFlowID AS ApprovalFlowId,
                                    LAW.ApproverUID AS AApproverId,LAW.ApproverUID,
                                    LAW.ApproverName AS AccountApproverName,
                                    LAW.ApprovalStatus AS AccountApprovalStatus,
                                    LAW.ApprovedAmount AS AccountApprovedAmount,
                                    LAW.ApprovalDate AS AccountApprovalDate,
                                    LAW.Comments AS AccountComments
                                    FROM dbo.Loan_AdvancesRequest LAR
                                    INNER JOIN dbo.Users U ON LAR.UserID = U.UserID
                                    INNER JOIN dbo.CompanyMaster CM ON LAR.CompanyID = CM.CompanyID
                                    LEFT JOIN dbo.Loan_ApprovalWorkflow LAW ON LAR.LoanId = LAW.LoanId
                                    WHERE LAR.CompanyID = @companyID  AND (LAR.Status = 'Approved' OR LAW.ApprovalStatus = 'Approved') order by LAR.LoanId desc";
                var parameters = new Dictionary<string, object>
                {
                    { "@companyID", companyID }
                };
                var data = await ExecuteReaderAsync(query, parameters);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }

        }
        #region Loan Disbursment
        public async Task<IActionResult> GETDESCBURSEMENT()
        {
            try
            {
                var companyID = CurrentCompanyId;

                // Call the stored procedure
                string query = "EXEC sp_GetLoanDisbursementOrRequest @CompanyID";

                var parameters = new Dictionary<string, object>
                {
                    { "@CompanyID", companyID }
                };

                var data = await ExecuteReaderAsync(query, parameters);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> SaveDisbursement([FromBody] LoanDisbursement data)
        {

            try
            {
                var userId = CurrentUserId;
                var userName = CurrentUserName;
                var generator = new Genrate_Query();
                data.DisbursedByUID = userId;
                data.DisbursedByName = userName;
                string query;
                if (data.DisbursementID == 0)
                {
                    data.DisbursementID = 0;
                    query = generator.GenerateInsertQuery(data, "Loan_Disbursement", "DisbursementID");
                }
                else
                {
                    query = generator.GenerateUpdateQuery(data, "Loan_Disbursement", "DisbursementID", data.DisbursementID.ToString(), "");
                }
                await ExecuteNonQueryAsync(query);
                return Json(new { Success = true, Message = "Data saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }

        }
        [HttpPost]
        public async Task<IActionResult> EMPLOYEEUPDATION([FromBody] LoanStatusRequest request)
        {
            try
            {
                string query = @"
            UPDATE Loan_ApprovalWorkflow
            SET ApprovalStatus = @Status
            WHERE LoanId = @LoanId;

            UPDATE Loan_AdvancesRequest
            SET Status = @Status
            WHERE LoanId = @LoanId;";

                await using SqlConnection con =
                    new SqlConnection(_configuration.GetConnectionString("ErpConnection"));

                await using SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@LoanId", request.LoanId);
                cmd.Parameters.AddWithValue("@Status", request.Status);

                await con.OpenAsync();
                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                return Json(new
                {
                    success = true,
                    message = $"Loan status updated to {request.Status}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loan status update failed");
                return StatusCode(500, ex.Message);
            }
        }
        #endregion
        public async Task<IActionResult> GetLoanEMIData(int companyId, int month, int year)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                // Validate parameters
                if (companyId <= 0)
                {
                    return BadRequest(new { success = false, message = "CompanyId must be greater than 0" });
                }

                if (month < 1 || month > 12)
                {
                    return BadRequest(new { success = false, message = "Month must be between 1 and 12" });
                }

                if (year < 2000 || year > DateTime.Now.Year + 5)
                {
                    return BadRequest(new { success = false, message = "Invalid year provided" });
                }

                var dataList = new List<Dictionary<string, object>>();
                string dataSource = "None";

                await using SqlConnection con = new SqlConnection(connectionString);
                await using SqlCommand cmd = new SqlCommand("sp_GetLoanEMIData", con);
                cmd.CommandType = CommandType.StoredProcedure;

                // Add parameters
                cmd.Parameters.AddWithValue("@CompanyID", companyId);
                cmd.Parameters.AddWithValue("@Month", month);
                cmd.Parameters.AddWithValue("@Year", year);

                await con.OpenAsync();
                await using SqlDataReader rdr = await cmd.ExecuteReaderAsync();

                // Check if any data returned
                if (rdr.HasRows)
                {
                    // Determine data source from first column
                    // If DeductionID exists, it's from Deduction table, else from Schedule
                    bool isDeduction = false;
                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        if (rdr.GetName(i).Equals("DeductionID", StringComparison.OrdinalIgnoreCase))
                        {
                            isDeduction = true;
                            break;
                        }
                    }
                    dataSource = isDeduction ? "Deduction" : "Schedule";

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
                            else if (rdr.GetValue(i) is decimal dec)
                            {
                                // Format decimal values to 2 decimal places
                                row[col] = Math.Round(dec, 2);
                            }
                            else
                            {
                                row[col] = rdr.GetValue(i);
                            }
                        }

                        dataList.Add(row);
                    }
                }

                return Json(new
                {
                    success = true,
                    message = dataList.Count > 0 ? $"Data retrieved from {dataSource} table" : "No data found for the specified criteria",
                    dataSource = dataSource,
                    count = dataList.Count,
                    data = dataList
                });
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SQL Error in GetLoanEMIData for CompanyId: {CompanyId}, Month: {Month}, Year: {Year}", companyId, month, year);
                return StatusCode(500, new { success = false, message = "Database error occurred", details = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetLoanEMIData failed for CompanyId: {CompanyId}, Month: {Month}, Year: {Year}", companyId, month, year);
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        public async Task<IActionResult> SAVEEMIAMOUNTS([FromBody] List<EMIScheduleSaveModel> data)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var jsonData = JsonConvert.SerializeObject(data);

                // TODO: pull these from the authenticated user context instead of hardcoding
                int currentUserId = CurrentUserId;
                string currentUserName = CurrentUserName;

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();

                    // Execute main EMI schedule + deduction update
                    using (var cmd = new SqlCommand("USP_UpdateEMIScheduleAndDeduction", connection))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@JSONData", jsonData);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (reader.Read() && !Convert.ToBoolean(reader["Success"]))
                                return BadRequest(new { success = false, message = reader["Message"].ToString() });
                        }
                    }

                    // Update outstanding balance for ALL users, then check each for closure
                    var userGroups = data
                        .GroupBy(x => x.UserID)
                        .Select(g => new { UserID = g.Key })
                        .ToList();

                    foreach (var group in userGroups)
                    {
                        // Get LoanId for this UserID
                        int? loanId = null;
                        using (var cmd = new SqlCommand(
                            "SELECT TOP 1 LoanId FROM Loan_AdvancesRequest WHERE UserID = @UserID",
                            connection))
                        {
                            cmd.Parameters.AddWithValue("@UserID", group.UserID);
                            var result = await cmd.ExecuteScalarAsync();
                            if (result != null)
                                loanId = Convert.ToInt32(result);
                        }

                        if (loanId == null)
                            continue;

                        // Update outstanding balance (existing SP)
                        using (var updateCmd = new SqlCommand("sp_UpdateOutstandingBalance", connection))
                        {
                            updateCmd.CommandType = CommandType.StoredProcedure;
                            updateCmd.Parameters.AddWithValue("@LoanId", loanId.Value);
                            updateCmd.Parameters.AddWithValue("@UserId", group.UserID);
                            await updateCmd.ExecuteNonQueryAsync();
                        }

                        // Check whether this loan is now fully paid AND not yet closed
                        bool needsClosure = false;
                        using (var checkCmd = new SqlCommand(
                            @"SELECT CASE 
                          WHEN lar.BalanceAmount <= 0
                               AND NOT EXISTS (
                                   SELECT 1 FROM Loan_ClosureCertificate cc
                                   WHERE cc.LoanId = lar.LoanId AND cc.UserID = lar.UserID
                               )
                          THEN 1 ELSE 0 END
                      FROM Loan_AdvancesRequest lar
                      WHERE lar.LoanId = @LoanId AND lar.UserID = @UserID",
                            connection))
                        {
                            checkCmd.Parameters.AddWithValue("@LoanId", loanId.Value);
                            checkCmd.Parameters.AddWithValue("@UserID", group.UserID);
                            var result = await checkCmd.ExecuteScalarAsync();
                            needsClosure = result != null && Convert.ToBoolean(result);
                        }

                        if (needsClosure)
                        {
                            using (var closureCmd = new SqlCommand("sp_ProcessLoanClosure", connection))
                            {
                                closureCmd.CommandType = CommandType.StoredProcedure;
                                closureCmd.Parameters.AddWithValue("@LoanId", loanId.Value);
                                closureCmd.Parameters.AddWithValue("@UserID", group.UserID);
                                closureCmd.Parameters.AddWithValue("@ClosureType", "Normal");
                                closureCmd.Parameters.AddWithValue("@ClosedByUID", currentUserId);
                                closureCmd.Parameters.AddWithValue("@ClosedByName", currentUserName);
                                closureCmd.Parameters.AddWithValue("@Remarks", "Auto-closed - final EMI paid in full");

                                using (var reader = await closureCmd.ExecuteReaderAsync())
                                {
                                    if (reader.Read() && !Convert.ToBoolean(reader["Success"]))
                                    {
                                        // Don't fail the whole batch over a closure hiccup -
                                        // the EMI itself was already recorded successfully.
                                        // Log it so it can be closed manually / retried.
                                        _logger?.LogWarning(
                                            "Loan closure failed for LoanId {LoanId}, UserID {UserID}: {Message}",
                                            loanId.Value, group.UserID, reader["Message"].ToString());
                                    }
                                }
                            }
                        }
                    }

                    return Ok(new { success = true, message = "Operation completed successfully" });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }
        public class EMIScheduleSaveModel
        {
            public int ScheduleID { get; set; }
            public decimal EMIAmount { get; set; }
            public int UserID { get; set; }
            public int CompanyID { get; set; }
            public int Month { get; set; }
            public int Year { get; set; }
            public string UserName { get; set; }
            public int InstallmentNo { get; set; }
            public DateTime DueDate { get; set; }
            public string Status { get; set; }
        }

        /// <summary>
        /// Check if any employees have pending EMIs for the selected month
        /// </summary>
        [HttpGet]
        public async Task<JsonResult> CheckPendingEMI(int companyId, int month, int year)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                List<string> employeeNames = new List<string>();

                // SQL Query to get employees with pending EMIs
                string query = @"
            SELECT DISTINCT u.FullName
            FROM Loan_EMISchedule les
            INNER JOIN Users u ON les.UserID = u.UserID
            WHERE les.CompanyID = @CompanyId
                AND les.Status != 'Paid'
                AND MONTH(les.DueDate) = @Month
                AND YEAR(les.DueDate) = @Year
                AND les.EMIAmount > 0";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CompanyId", companyId);
                        cmd.Parameters.AddWithValue("@Month", month);
                        cmd.Parameters.AddWithValue("@Year", year);

                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                string name = reader["FullName"]?.ToString() ?? "Unknown";
                                employeeNames.Add(name);
                            }
                        }
                    }
                }

                // Return result
                if (employeeNames.Count > 0)
                {
                    return Json(new
                    {
                        success = true,
                        hasPendingEMI = true,
                        employees = employeeNames,
                        totalCount = employeeNames.Count,
                        message = $"EMI pending for {employeeNames.Count} employee(s)"
                    });
                }
                else
                {
                    return Json(new
                    {
                        success = true,
                        hasPendingEMI = false,
                        employees = new List<string>(),
                        totalCount = 0,
                        message = "No pending EMIs found"
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    hasPendingEMI = false,
                    message = "Error checking EMIs: " + ex.Message
                });
            }
        }


    }
}
