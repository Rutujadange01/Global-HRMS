using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Data;
using System.Data.SqlClient;
using System.Dynamic;
using System.Security.Claims;
using System.Threading.Tasks;
using TECHNOSYNCERP.Models;
using TECHNOSYNCERP.Models.TECHNOSYNCERP.Models;
using static TECHNOSYNCERP.Controllers.EmployeeController;

namespace TECHNOSYNCERP.Controllers
{
    public class PayrollController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<PayrollController> _logger;

        public PayrollController(IConfiguration configuration, ILogger<PayrollController> logger)
        {
            _configuration = configuration;
            _logger = logger;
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

        // ==================== VIEWS ====================
       
        public IActionResult DashboardPay()
        {
            return User.Identity.IsAuthenticated ? View() : RedirectToAction("Index", "Home");
        }

        [MenuAuthorize("ES")]
        public IActionResult EmployeeSalary()
        {
            return User.Identity.IsAuthenticated ? View() : RedirectToAction("Index", "Home");
        }

        [MenuAuthorize("PP")]
        public async Task<IActionResult> ProcessPayroll()
        {
            string connectionString = _configuration.GetConnectionString("ErpConnection");

            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            string departmentName = "";

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                await con.OpenAsync();

                // ✅ Correct Query
                string deptQuery = @"
            SELECT d.DepartmentName 
            FROM Users u
            INNER JOIN Master_DepartmentMaster d 
                ON u.DepartmentID = d.DepartmentID
            WHERE u.UserID = @UserID";

                using (SqlCommand cmd = new SqlCommand(deptQuery, con))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    var result = await cmd.ExecuteScalarAsync();
                    departmentName = result?.ToString() ?? "";
                }
            }

            // ✅ Send to View
            ViewBag.Department = departmentName;

            return User.Identity.IsAuthenticated
                ? View()
                : RedirectToAction("Index", "Home");
        }

        [MenuAuthorize("LAA")]
        public IActionResult LoanAdvances()
        {
            return User.Identity.IsAuthenticated ? View() : RedirectToAction("Index", "Home");
        }

        [MenuAuthorize("ESD")]
        public IActionResult EmployeeDeduction()
        {
            return User.Identity.IsAuthenticated ? View() : RedirectToAction("Index", "Home");
        }
   
        public IActionResult Reports()
        {
            return User.Identity.IsAuthenticated ? View() : RedirectToAction("Index", "Home");
        }

        // ==================== SALARY COMPONENTS API ====================

        [HttpGet]
        public async Task<IActionResult> GetSalaryComponents(int? companyId = null)
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                string query = @"
            SELECT s.* FROM SalaryComponents s
            LEFT JOIN CompanyMaster c ON s.CompanyID = c.CompanyID
            WHERE s.IsActive = 1
                AND (
                    s.CompanyID IS NULL 
                    OR s.CompanyID = 0 
                    OR s.CompanyID = @companyId
                )
                AND (
                    c.CreatedByUId = @userId
                    OR c.CreatedByUId IN (
                        SELECT UserID FROM Users WHERE CreatedUserID = @userId
                    )
                    OR c.CompanyID IN (
                        SELECT CompanyID FROM Users WHERE UserID = @userId
                    )
                    OR c.CompanyID IN (
                        SELECT CompanyID FROM CompanyMaster WHERE CreatedByUId = @userId
                    )
                )
                ORDER BY s.PriorityOrder;";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.Add("@userId", SqlDbType.Int).Value = userId;
                        cmd.Parameters.Add("@companyId", SqlDbType.Int).Value = companyId ?? (object)DBNull.Value;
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

        // ==================== EMPLOYEE SALARY API ====================

        [HttpGet]
        public async Task<IActionResult> GetEmployeeSalaries()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var salaries = new List<Dictionary<string, object>>();

                await using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = @"  SELECT s.SalaryId,s.UserID,u.UserCode AS EmployeeCode, u.FullName AS EmployeeName, c.CompanyName,
                                s.EffectiveFrom, s.EffectiveTo,s.GrossSalary, s.MonthlySalary,s.IsActive FROM Payroll_EmployeeSalary s
                            INNER JOIN Users u ON s.UserID = u.UserID
                            INNER JOIN CompanyMaster c ON s.CompanyID = c.CompanyID
                            WHERE c.CreatedByUId = @userId
                                OR c.CreatedByUId IN
                                (
                                    SELECT UserID FROM Users WHERE CreatedUserID = @userId
                                )
                                OR c.CompanyID IN
                                (
                                    SELECT CompanyID FROM Users WHERE UserID = @userId
                                )
                                OR c.CompanyID IN
                                (
                                    SELECT CompanyID FROM CompanyMaster WHERE CreatedByUId = @userId
                                )
                                ORDER BY s.SalaryId DESC;";
                    await using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@userId", SqlDbType.Int).Value = userId;

                        await using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    string columnName = reader.GetName(i);
                                    object value = reader.IsDBNull(i) ? null : reader.GetValue(i);

                                    if (value is DateTime dateValue)
                                    {
                                        row[columnName] = dateValue.ToString("yyyy-MM-dd");
                                    }
                                    else if (value is bool boolValue)
                                    {
                                        row[columnName] = boolValue ? 1 : 0;
                                    }
                                    else
                                    {
                                        row[columnName] = value;
                                    }
                                }

                                salaries.Add(row);
                            }
                        }
                    }
                }

                return Json(new
                {
                    success = true,
                    data = salaries
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetEmployeeSalaries");

                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetEmployeesForSalary(int CompanyId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var employees = new List<object>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = @"
                    SELECT 
                        UserID, 
                        UserCode + ' - ' + FullName as DisplayName,
                        UserCode, 
                        FullName, 
                        ISNULL(MonthlyPayAmt, 0) as MonthlyPayAmt,
                        DepartmentID,
                        Designation,
                        DOJ
                    FROM Users 
                    WHERE CompanyID = @CompanyID AND IsActive = 1
                    ORDER BY FullName";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CompanyID", CompanyId);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    string columnName = reader.GetName(i);
                                    object value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                    row[columnName] = value;
                                }

                                employees.Add(row);
                            }
                        }
                    }
                }

                return Json(new { success = true, data = employees });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetEmployeesForSalary");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetEmployeeSalaryById(int salaryId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var data = new List<object>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = @" SELECT 
                            es.EffectiveFrom, es.EffectiveTo, ec.PESCId,
                            ec.SalaryComponentId, sc.ComponentName,es.CompanyID,
                            sc.ComponentCode, sc.ComponentType,
                            ec.ComValueYearly, ec.ComValueMonthly,
                            ec.GrossSalary,es.MonthlySalary, ec.SalaryId, ec.UserID
                            FROM Payroll_EmployeeSalary es
                            INNER JOIN Payroll_ESalaryComponent ec ON es.SalaryId = ec.SalaryId
                            INNER JOIN SalaryComponents sc ON ec.SalaryComponentId = sc.SalaryComponentId
                            WHERE es.SalaryId = @SalaryId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@SalaryId", salaryId);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    string columnName = reader.GetName(i);
                                    object value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                    row[columnName] = value;
                                }

                                data.Add(row);
                            }
                        }
                    }
                }

                return Json(new { success = true, data = data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetEmployeeSalaryById");
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveEmployeeSalary([FromBody] EmployeeSalaryModel model)
        {
            try
            {
                if (model == null)
                    return Json(new { Success = false, Message = "Invalid data" });

                if (model.UserID <= 0)
                    return Json(new { Success = false, Message = "Invalid User ID" });

                if (model.GrossSalary <= 0)
                    return Json(new { Success = false, Message = "Gross salary must be greater than 0" });

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    using (SqlTransaction transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                    {
                        try
                        {
                            int salaryId = model.SalaryId;

                            if (model.SalaryId == 0)
                            {
                                string insertSalaryQuery = @"
                        INSERT INTO Payroll_EmployeeSalary 
                        (
                            UserID,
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
                            @UserID,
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
                                    cmd.Parameters.AddWithValue("@UserID", model.UserID);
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
                                    salaryId = Convert.ToInt32(result);
                                }

                                await InsertSalaryComponents(conn, transaction, model, salaryId);
                            }
                            else
                            {
                                string updateSalaryQuery = @"
                        UPDATE Payroll_EmployeeSalary SET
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
                        WHERE SalaryId = @SalaryId";

                                using (SqlCommand cmd = new SqlCommand(updateSalaryQuery, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@SalaryId", model.SalaryId);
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

                                await DeleteSalaryComponents(conn, transaction, model.SalaryId);
                                await InsertSalaryComponents(conn, transaction, model, model.SalaryId);

                                salaryId = model.SalaryId;
                            }

                            transaction.Commit();

                            return Json(new
                            {
                                Success = true,
                                Message = "Salary saved successfully",
                                Data = salaryId
                            });
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            _logger.LogError(ex, "Transaction Error for UserID: {UserId}", model.UserID);
                            return Json(new { Success = false, Message = "Error while saving salary" });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Main Error for UserID: {UserId}", model?.UserID);
                return Json(new { Success = false, Message = "Unexpected error occurred" });
            }
        }
        private async Task InsertSalaryComponents(SqlConnection conn, SqlTransaction transaction, EmployeeSalaryModel model, int salaryId)
        {
            if (model.SalaryComponents?.Any() != true)
                return;

            foreach (var component in model.SalaryComponents.Where(c => c.ComValueYearly > 0))
            {
                string insertComponentQuery = @"
            INSERT INTO Payroll_ESalaryComponent 
            (UserID, SalaryComponentId, ComValueYearly, ComValueMonthly, GrossSalary, SalaryId)
            VALUES 
            (@UserID, @SalaryComponentId, @ComValueYearly, @ComValueMonthly, @GrossSalary, @SalaryId)";

                using (SqlCommand cmd = new SqlCommand(insertComponentQuery, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@UserID", model.UserID);
                    cmd.Parameters.AddWithValue("@SalaryComponentId", component.SalaryComponentId);
                    cmd.Parameters.AddWithValue("@ComValueYearly", component.ComValueYearly);
                    cmd.Parameters.AddWithValue("@ComValueMonthly", component.ComValueMonthly);
                    cmd.Parameters.AddWithValue("@GrossSalary", model.GrossSalary);
                    cmd.Parameters.AddWithValue("@SalaryId", salaryId);

                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }

        private async Task DeleteSalaryComponents(SqlConnection conn, SqlTransaction transaction, int salaryId)
        {
            string deleteComponentsQuery = "DELETE FROM Payroll_ESalaryComponent WHERE SalaryId = @SalaryId";
            using (SqlCommand cmd = new SqlCommand(deleteComponentsQuery, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@SalaryId", salaryId);
                await cmd.ExecuteNonQueryAsync();
            }
        }

        // ==================== ENHANCED PAYROLL PROCESSING ====================


        public async Task<IActionResult> GenerateNotification([FromBody] GenerateNotificationRequest request)
        {
            try
            {
                // Validate request
                if (request == null || request.CompanyId <= 0 || request.Month <= 0 || request.Year <= 0)
                {
                    return Json(new
                    {
                        Success = false,
                        Message = "Invalid parameters. Please select Company, Month, and Year."
                    });
                }

                // Get current user info from claims
                int createdByUId = 0;
                string createdByUName = "";

                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                string userName = User.FindFirstValue(ClaimTypes.Name);

                if (!string.IsNullOrEmpty(userId))
                {
                    createdByUId = Convert.ToInt32(userId);
                }

                if (!string.IsNullOrEmpty(userName))
                {
                    createdByUName = userName;
                }
                else
                {
                    var nameClaim = User.FindFirst(ClaimTypes.Name);
                    if (nameClaim != null)
                    {
                        createdByUName = nameClaim.Value;
                    }
                }

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    // Check if notification already exists for this month/year/company
                    using (SqlCommand checkCmd = new SqlCommand(@"
                SELECT COUNT(*) FROM SalaryNotification 
                WHERE UserID IN (SELECT UserID FROM Users WHERE CompanyID = @CompanyID)
                AND Months = @MonthYear", conn))
                    {
                        string monthYear = $"{request.Year}-{request.Month:D2}-01";
                        checkCmd.Parameters.AddWithValue("@CompanyID", request.CompanyId);
                        checkCmd.Parameters.AddWithValue("@MonthYear", monthYear);

                        int count = (int)(await checkCmd.ExecuteScalarAsync() ?? 0);
                        if (count > 0)
                        {
                            return Json(new
                            {
                                Success = false,
                                Message = "Notification already generated for this month. Please delete existing records if you want to regenerate."
                            });
                        }
                    }

                    // Execute the stored procedure
                    using (SqlCommand cmd = new SqlCommand("sp_NCMProcessPayroll", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.CommandTimeout = 300; // 5 minutes timeout for large data processing

                        // Add parameters
                        cmd.Parameters.AddWithValue("@CompanyID", request.CompanyId);
                        cmd.Parameters.AddWithValue("@Month", request.Month);
                        cmd.Parameters.AddWithValue("@Year", request.Year);
                        cmd.Parameters.AddWithValue("@CreatedByUId", createdByUId);
                        cmd.Parameters.AddWithValue("@CreatedByUName", createdByUName ?? "System");

                        // Execute the stored procedure
                        await cmd.ExecuteNonQueryAsync();

                        return Json(new
                        {
                            Success = true,
                            Message = $"Notification generated successfully."
                        });
                    }
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SQL Error in GenerateNotification for Company:{CompanyId}, Month:{Month}, Year:{Year}",
                    request?.CompanyId, request?.Month, request?.Year);

                return Json(new
                {
                    Success = false,
                    Message = "Database error: " + ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GenerateNotification for Company:{CompanyId}, Month:{Month}, Year:{Year}",
                    request?.CompanyId, request?.Month, request?.Year);

                return Json(new
                {
                    Success = false,
                    Message = "Error generating notification: " + ex.Message
                });
            }
        }

        // Request model class
        public class GenerateNotificationRequest
        {
            public int CompanyId { get; set; }
            public int Month { get; set; }
            public int Year { get; set; }
        }

        // ==================== PAYROLL LIST API ====================
        [HttpPost]
        public async Task<IActionResult> ProcessPayroll([FromBody] ProcessPayrollRequest request)
        {
            try
            {
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                string userName = User.FindFirstValue(ClaimTypes.Name);

                int processedByUId = 0;
                string processedByUName = userName ?? "System";

                if (!string.IsNullOrEmpty(userId))
                {
                    processedByUId = Convert.ToInt32(userId);
                }

                // If userName is null, try to get from other claim types
                if (string.IsNullOrEmpty(processedByUName) || processedByUName == "System")
                {
                    var nameClaim = User.FindFirst("UserName") ?? User.FindFirst("name");
                    if (nameClaim != null)
                    {
                        processedByUName = nameClaim.Value;
                    }
                }

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                // Execute stored procedure for payroll processing
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    using (SqlCommand cmd = new SqlCommand("PAYROLL_ProcessPayroll", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.CommandTimeout = 300; // 5 minutes timeout

                        // Input parameters
                        cmd.Parameters.AddWithValue("@CompanyID", request.CompanyId);
                        cmd.Parameters.AddWithValue("@Month", request.Month);
                        cmd.Parameters.AddWithValue("@Year", request.Year);
                        cmd.Parameters.AddWithValue("@ProcessedByUId", processedByUId);
                        cmd.Parameters.AddWithValue("@ProcessedByUName", processedByUName);

                        // Execute the stored procedure
                        await cmd.ExecuteNonQueryAsync();

                        _logger.LogInformation("Payroll processed successfully for Company:{CompanyId}, Month:{Month}, Year:{Year} by User:{UserName}",
                            request.CompanyId, request.Month, request.Year, processedByUName);

                        return Json(new
                        {
                            success = true,
                            message = "Payroll processed successfully"
                        });
                    }
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SQL Error in ProcessPayroll for Company:{CompanyId}, Month:{Month}, Year:{Year}",
                    request?.CompanyId, request?.Month, request?.Year);

                return Json(new
                {
                    success = false,
                    message = "Database error occurred while processing payroll: " + ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProcessPayroll for Company:{CompanyId}, Month:{Month}, Year:{Year}",
                    request?.CompanyId, request?.Month, request?.Year);

                return Json(new
                {
                    success = false,
                    message = "Error processing payroll: " + ex.Message
                });
            }
        }
        public async Task<IActionResult> DELETEPAYROLL(int id)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();

                    // 1. Delete from details table first (Payroll_EmployeePayroll)
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM Payroll_EmployeePayroll WHERE PayrollId = @PayrollId", con))
                    {
                        cmd.Parameters.AddWithValue("@PayrollId", id);
                        int detailsDeleted = await cmd.ExecuteNonQueryAsync();
                        Console.WriteLine($"Deleted {detailsDeleted} employee payroll records");
                    }

                    // 2. Delete from header table (Payroll_Processing)
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM Payroll_Processing WHERE PayrollId = @PayrollId", con))
                    {
                        cmd.Parameters.AddWithValue("@PayrollId", id);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return Json(new { success = true, message = "Payroll deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetPayrollList(int? companyId, int? month, int? year)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var payrolls = new List<Dictionary<string, object>>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = @"SELECT   p.*, 
                    u.Username AS ProcessedByName,  c.CompanyName
                FROM Payroll_Processing p
                LEFT JOIN Users u ON p.ProcessedBy = u.UserID
                LEFT JOIN CompanyMaster c  ON p.CompanyID = c.CompanyID
                WHERE p.CompanyID = @CompanyID AND (@Month IS NULL OR p.Month = @Month)
                  AND (@Year IS NULL OR p.Year = @Year)
                ORDER BY p.CreatedDate DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);
                        cmd.Parameters.AddWithValue("@Month", (object?)month ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Year", (object?)year ?? DBNull.Value);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    var columnName = reader.GetName(i);
                                    var value = reader.IsDBNull(i) ? null : reader.GetValue(i);

                                    row[columnName] = value;
                                }

                                // ✅ Optional: Add MonthName extra field
                                if (row.ContainsKey("Month") && row.ContainsKey("Year") &&
                                    row["Month"] != null && row["Year"] != null)
                                {
                                    int m = Convert.ToInt32(row["Month"]);
                                    int y = Convert.ToInt32(row["Year"]);
                                    row["MonthName"] = new DateTime(y, m, 1).ToString("MMMM");
                                }

                                payrolls.Add(row);
                            }
                        }
                    }
                }

                return Json(new { Success = true, Data = payrolls });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetPayrollList");
                return Json(new { Success = false, Message = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetEmployeePayrollDetails(int payrollId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var payrolls = new List<Dictionary<string, object>>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = @"SELECT 
                                    p.*,
                                    d.DepartmentName
                                FROM Payroll_EmployeePayroll p
                                INNER JOIN Master_DepartmentMaster d 
                                    ON p.DepartmentID = d.DepartmentID
                                WHERE p.PayrollId=@payrollId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@payrollId", payrollId); ;

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    var columnName = reader.GetName(i);
                                    var value = reader.IsDBNull(i) ? null : reader.GetValue(i);

                                    row[columnName] = value;
                                }

                                // ✅ Optional: Add MonthName extra field
                                if (row.ContainsKey("Month") && row.ContainsKey("Year") &&
                                    row["Month"] != null && row["Year"] != null)
                                {
                                    int m = Convert.ToInt32(row["Month"]);
                                    int y = Convert.ToInt32(row["Year"]);
                                    row["MonthName"] = new DateTime(y, m, 1).ToString("MMMM");
                                }

                                payrolls.Add(row);
                            }
                        }
                    }
                }

                return Json(new { Success = true, Data = payrolls });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetPayrollList");
                return Json(new { Success = false, Message = ex.Message });
            }
        }

        public async Task<IActionResult> ExportPayrollDetails(int payrollId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                var payrolls = new List<Dictionary<string, object>>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = @"SELECT  p.*, d.DepartmentName
                                   FROM Payroll_EmployeePayroll p
                                INNER JOIN Master_DepartmentMaster d   ON p.DepartmentID = d.DepartmentID
                                WHERE p.PayrollId=@payrollId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@payrollId", payrollId); ;

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    var columnName = reader.GetName(i);
                                    var value = reader.IsDBNull(i) ? null : reader.GetValue(i);

                                    row[columnName] = value;
                                }

                                // ✅ Optional: Add MonthName extra field
                                if (row.ContainsKey("Month") && row.ContainsKey("Year") &&
                                    row["Month"] != null && row["Year"] != null)
                                {
                                    int m = Convert.ToInt32(row["Month"]);
                                    int y = Convert.ToInt32(row["Year"]);
                                    row["MonthName"] = new DateTime(y, m, 1).ToString("MMMM");
                                }

                                payrolls.Add(row);
                            }
                        }
                    }
                }

                return Json(new { Success = true, Data = payrolls });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetPayrollList");
                return Json(new { Success = false, Message = ex.Message });
            }
        }


        [HttpPost]
        public async Task<IActionResult> VerifyPayroll([FromBody] VerifyPayrollRequest request)
        {
            try
            {
                if (request == null || request.PayrollId <= 0)
                {
                    return Json(new { success = false, message = "Invalid payroll ID" });
                }

                // Get current user information (using same pattern as ProcessPayroll)
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                string userName = User.FindFirstValue(ClaimTypes.Name);

                int approvedByUId = 0;
                string approvedByUName = userName ?? "System";

                if (!string.IsNullOrEmpty(userId))
                {
                    approvedByUId = Convert.ToInt32(userId);
                }

                // If userName is null, try to get from other claim types
                if (string.IsNullOrEmpty(approvedByUName) || approvedByUName == "System")
                {
                    var nameClaim = User.FindFirst("UserName") ?? User.FindFirst("name");
                    if (nameClaim != null)
                    {
                        approvedByUName = nameClaim.Value;
                    }
                }

                string connectionString = _configuration.GetConnectionString("ErpConnection");

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // First check if the payroll exists and has status 'P' (Pending)
                            string checkSql = "SELECT Status FROM Payroll_Processing WHERE PayrollId = @PayrollId";

                            using (SqlCommand checkCmd = new SqlCommand(checkSql, conn, transaction))
                            {
                                checkCmd.Parameters.AddWithValue("@PayrollId", request.PayrollId);

                                object result = await checkCmd.ExecuteScalarAsync();
                                string currentStatus = result?.ToString();

                                if (currentStatus == null)
                                {
                                    return Json(new { success = false, message = "Payroll not found" });
                                }
                            }

                            // Update the payroll status to Verified (V) in Payroll_Processing table
                            string updateProcessingSql = @"
                        UPDATE Payroll_Processing 
                        SET Status = 'V',
                            ApprovedBy = @ApprovedByUId,
                            ApprovedDate = GETDATE(),
                            Remarks = CASE 
                                WHEN @Remarks IS NOT NULL AND @Remarks != '' THEN 
                                    ISNULL(Remarks + ' | ', '') + @Remarks 
                                ELSE Remarks 
                            END,
                            UpdatedByUId = @ApprovedByUId,
                            UpdatedByUName = @ApprovedByUName,
                            UpdatedDate = GETDATE()
                        WHERE PayrollId = @PayrollId";

                            using (SqlCommand cmd = new SqlCommand(updateProcessingSql, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@PayrollId", request.PayrollId);
                                cmd.Parameters.AddWithValue("@ApprovedByUId", approvedByUId);
                                cmd.Parameters.AddWithValue("@ApprovedByUName", approvedByUName);
                                cmd.Parameters.AddWithValue("@Remarks", string.IsNullOrEmpty(request.Remarks) ? DBNull.Value : (object)request.Remarks);

                                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                                if (rowsAffected == 0)
                                {
                                    await transaction.RollbackAsync();
                                    return Json(new { success = false, message = "No changes made to the payroll" });
                                }
                            }

                            // Update all employee payroll records for this payroll in Payroll_EmployeePayroll table
                            string updateEmployeeSql = @"
                        UPDATE Payroll_EmployeePayroll 
                        SET IsVerified = 1,
                            VerifiedBy = @VerifiedBy,
                            VerifiedDate = GETDATE()
                        WHERE PayrollId = @PayrollId";

                            using (SqlCommand empCmd = new SqlCommand(updateEmployeeSql, conn, transaction))
                            {
                                empCmd.Parameters.AddWithValue("@PayrollId", request.PayrollId);
                                empCmd.Parameters.AddWithValue("@VerifiedBy", approvedByUId);

                                int employeeRowsAffected = await empCmd.ExecuteNonQueryAsync();

                                _logger.LogInformation("Updated {Count} employee payroll records for PayrollId:{PayrollId}",
                                    employeeRowsAffected, request.PayrollId);
                            }

                            // Commit the transaction
                            await transaction.CommitAsync();

                            _logger.LogInformation("Payroll verified successfully. PayrollId:{PayrollId} by User:{UserName}",
                                request.PayrollId, approvedByUName);

                            return Json(new
                            {
                                success = true,
                                message = "Payroll verified successfully"
                            });
                        }
                        catch (Exception ex)
                        {
                            // Rollback transaction if any error occurs
                            await transaction.RollbackAsync();
                            throw; // Re-throw to be caught by outer catch
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SQL Error in VerifyPayroll for PayrollId:{PayrollId}", request?.PayrollId);
                return Json(new
                {
                    success = false,
                    message = "Database error occurred while verifying payroll: " + ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in VerifyPayroll for PayrollId:{PayrollId}", request?.PayrollId);
                return Json(new
                {
                    success = false,
                    message = "Error verifying payroll: " + ex.Message
                });
            }
        }
        public class VerifyPayrollRequest
        {
            public int PayrollId { get; set; }
            public string Remarks { get; set; }
            public string Status { get; set; }
        }

        // ====================  Loan Application ====================
        public async Task<IActionResult> INSERTLoan([FromBody] LoanAdvances data)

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
                if (data.LoanId == 0)

                {

                    data.LoanId = 0;

                    query = generator.GenerateInsertQuery(data, "Payroll_LoanAdvances", "LoanId");

                }

                else

                {

                    query = generator.GenerateUpdateQuery(data, "Payroll_LoanAdvances", "LoanId", data.LoanId.ToString(), "");

                }

                await ExecuteNonQueryAsync(query);

                return Json(new { Success = true, Message = "Data saved successfully." });

            }

            catch (Exception ex)

            {

                return StatusCode(500, new { Success = false, Message = ex.Message });

            }

        }
        public async Task<IActionResult> CancleLoan([FromBody] cancleLoanAdvances data)
        {
            try
            {
                if (data.LoanId == null || data.LoanId == 0)
                {
                    return BadRequest(new { Success = false, Message = "Invalid LoanId" });
                }

                string query = @"
            UPDATE Payroll_LoanAdvances
            SET 
                Status = @Status,
                Remarks = @Remarks
            WHERE LoanId = @LoanId";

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
        public async Task<IActionResult> GETLOAN()

        {

            try

            {

                string query = @"SELECT 

                     la.*, 

                     u.FullName, 

                     u2.FullName as ApprovedByName, 

                     c.CompanyName 

                  FROM Payroll_LoanAdvances la 

                  LEFT JOIN HRSYNC.dbo.Users u 

                     ON la.UserID = u.UserID

                  LEFT JOIN HRSYNC.dbo.Users u2 

                     ON la.ApprovedBy = u2.UserID

                  LEFT JOIN HRSYNC.dbo.CompanyMaster c  

                     ON la.CompanyID = c.CompanyID 

                  ORDER BY la.LoanId DESC";

                var data = await ExecuteReaderAsync(query);

                return Json(data);

            }

            catch (Exception ex)

            {

                return StatusCode(500, new { Success = false, Message = ex.Message });

            }

        }

        public async Task<IActionResult> GETLOANE()

        {

            var userId = CurrentUserId;

            try

            {

                string query = $@"SELECT la.*, u.FullName, u2.FullName as ApprovedBy, c.CompanyName FROM Payroll_LoanAdvances la 

                     LEFT JOIN Users u ON la.UserID = u.UserID 

                     LEFT JOIN Users u2 ON la.ApprovedBy = u2.UserID 

                     LEFT JOIN CompanyMaster c  ON la.CompanyID = c.CompanyID 

                   WHERE la.UserID = {userId}";

                var data = await ExecuteReaderAsync(query);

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
                string query = "DELETE FROM Payroll_LoanAdvances WHERE LoanId = @ID";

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
        // ==================== DASHBOARD API ====================

        [HttpGet]
        public async Task<IActionResult> GetPayrollData(int month, int companyId, int year, string payrollType)
        {
            try
            {
                // Header query parameters (includes Year and CompanyID if needed)
                var headerParams = new Dictionary<string, object>
                    {
                        { "@Month", month },
                        { "@Year", year }
                    };

                string headerQuery = @"SELECT * 
                               FROM Payroll_Processing 
                               WHERE Month = @Month 
                               AND Year = @Year";

                if (companyId > 0)
                {
                    headerQuery += " AND CompanyID = @CompanyID";
                    headerParams.Add("@CompanyID", companyId);
                }

                // Detail query parameters (only Month, no Year, no CompanyID)
               var detailParams = new Dictionary<string, object>
{
    { "@Month", month },
    { "@Year", year }
};

string detailQuery = @"SELECT ec.*, sc.DepartmentName
                    FROM Payroll_EmployeePayroll ec
                    INNER JOIN Master_DepartmentMaster sc ON ec.DepartmentID = sc.DepartmentID
                    INNER JOIN Payroll_Processing pp ON ec.PayrollId = pp.PayrollId
                    WHERE ec.Months = @Month
                    AND pp.Year = @Year";

if (companyId > 0)
{
    detailQuery += " AND pp.CompanyID = @CompanyID";
    detailParams.Add("@CompanyID", companyId);
}

var headerData = await ExecuteQueryAsync(headerQuery, headerParams);
var detailData = await ExecuteQueryAsync(detailQuery, detailParams);
                return Json(new
                {
                    Success = true,
                    Header = headerData,
                    Details = detailData
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> GetReportNC(int month, int companyId, int year, string payrollType)
        {
            try
            {
                var queryParams = new Dictionary<string, object>
        {
            { "@Month", month },
            { "@Year", year },
            { "@CompanyId", companyId }
        };

                // Query with YEAR(CreatedDate) filter only (without MONTH)
                string query = @"
            SELECT * 
            FROM SalaryNotification 
            WHERE Months = @Month 
                AND CompanyID = @CompanyId
                AND YEAR(CreatedDate) = @Year";

                // Optional: Add ordering
                query += " ORDER BY Username, CreatedDate DESC";

                var data = await ExecuteQueryAsync(query, queryParams);

                return Json(new
                {
                    Success = true,
                    Data = data,
                    Month = month,
                    Year = year,
                    CompanyId = companyId,
                    PayrollType = payrollType,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        // payroll employee deduction 
        public class Deductions

        {

            public int? ID { get; set; }

            public int? UserID { get; set; }

            public int? CompanyID { get; set; }

            public decimal? DeductAmount { get; set; }

            public DateTime? DeductionDate { get; set; }

            public string? Reason { get; set; }

            public int? CreatedByUId { get; set; }

            public int? UpdatedByUId { get; set; }

            public string? CreatedByUName { get; set; }

            public string? UpdatedByUName { get; set; }

            public DateTime? CreatedDate { get; set; }

            public DateTime? UpdatedDate { get; set; }

        }
        public async Task<IActionResult> INSERTDeduction([FromBody] Deductions data)

        {

            try

            {

                var userId = CurrentUserId;

                var userName = CurrentUserName;

                var generator = new Genrate_Query();

                data.CreatedDate = DateTime.Now;

                data.UpdatedDate = DateTime.Now;

                data.CreatedByUId = userId;

                data.UpdatedByUId = userId;

                data.CreatedByUName = userName;

                data.UpdatedByUName = userName;


                string query;

                if (data.ID == 0)

                {

                    data.ID = 0;

                    query = generator.GenerateInsertQuery(data, "Payroll_EmpDeduction", "ID");

                }

                else

                {

                    query = generator.GenerateUpdateQuery(data, "Payroll_EmpDeduction", "ID", data.ID.ToString(), "");

                }

                await ExecuteNonQueryAsync(query);

                return Json(new { Success = true, Message = "Data saved successfully." });

            }

            catch (Exception ex)

            {

                return StatusCode(500, new { Success = false, Message = ex.Message });

            }

        }
        public async Task<IActionResult> GETDEDUCTIONS()
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                string query = @"SELECT la.*, u.FullName,c.CompanyName FROM Payroll_EmpDeduction la
                                LEFT JOIN Users u ON la.UserID = u.UserID
                                LEFT JOIN CompanyMaster c ON la.CompanyID = c.CompanyID
                                WHERE c.CreatedByUId = @userId
                                    OR c.CreatedByUId IN
                                    (
                                        SELECT UserID FROM Users WHERE CreatedUserID = @userId
                                    )
                                    OR c.CompanyID IN
                                    (
                                        SELECT CompanyID FROM Users WHERE UserID = @userId
                                    )
                                    OR c.CompanyID IN
                                    (
                                        SELECT CompanyID FROM CompanyMaster WHERE CreatedByUId = @userId
                                    )
                                    ORDER BY la.ID DESC;";
                var parameters = new Dictionary<string, object> { { "userId",userId} };
                var data = await ExecuteReaderAsync(query,parameters);
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
        public async Task<IActionResult> DELETEDeduction(int id)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                string query = "DELETE FROM Payroll_EmpDeduction WHERE ID = @ID";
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
        public async Task<List<Dictionary<string, object>>> ExecuteQueryAsync(string query, Dictionary<string, object> parameters)
        {
            var result = new List<Dictionary<string, object>>();

            string connectionString = _configuration.GetConnectionString("ErpConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                await conn.OpenAsync();

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    // Add parameters
                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                        }
                    }

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>();

                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                row[reader.GetName(i)] = reader.IsDBNull(i)
                                    ? null
                                    : reader.GetValue(i);
                            }

                            result.Add(row);
                        }
                    }
                }
            }

            return result;
        }
        [HttpGet]
        public async Task<IActionResult> GetByName([FromQuery] string name)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    return BadRequest(new { message = "Name parameter is required" });
                }

                using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
                {
                    await con.OpenAsync();

                    // Fix: Use correct column names (EmployeeId, not UserID)
                    string query = @"SELECT UserID, CompanyId, Username
                     FROM Users 
                     WHERE FullName = @FullName";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@FullName", name);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var result = new
                                {
                                    employeeId = reader["UserID"].ToString(),
                                    companyId = reader["CompanyId"].ToString(),
                                    username = reader["Username"].ToString()
                                };

                                return Ok(result);                     
                            }
                            else
                            {
                                return NotFound(new { message = "Employee not found" });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
        //SaleryRevisionLetter
        #region
        [MenuAuthorize("SRL")]
        public IActionResult SaleryRevisionLetter()
        {
            return User.Identity.IsAuthenticated ? View() : RedirectToAction("Index", "Home");
        }
        private string GetEmailBody(string candidateName, string companyName, string documentType)

        {

            string currentDate = DateTime.Now.ToString("dd/MM/yyyy");

            // For Salary Revision Letter - Different format

            if (documentType == "Salary Revision Letter")

            {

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
 
                <div class='subject'>Subject: {documentType}</div>
 
                <div class='salutation'>Dear {candidateName},</div>
 
                <div class='content-text'>
<p>Please find attached your <strong>{documentType}</strong> document.</p>
<p>Kindly review the attached document thoroughly.</p>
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

            // For Offer Letter and Appointment Letter - Original format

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
    }
}
