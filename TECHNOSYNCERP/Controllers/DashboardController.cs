using Dapper;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;
using System.Security.Claims;

namespace TECHNOSYNCERP.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IConfiguration _configuration;

        public DashboardController(ILogger<DashboardController> logger, IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Dashboard()
        {
            return View();
        }

        private int GetCurrentUserId() => Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        private string GetCurrentUserName() => User.FindFirstValue(ClaimTypes.Name) ?? "System";
        private int GetCompanyId() => Convert.ToInt32(User.FindFirstValue("CompanyID") ?? "0");

        public async Task<IActionResult> GETADMINCOMPANY()
        {
            try
            {
                int userId = GetCurrentUserId();
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                string query = @"SELECT DISTINCT CM.CompanyID,CM.CompanyName, U.UserID,U.Username FROM CompanyMaster CM
                        LEFT JOIN Users U ON CM.CreatedByUId = U.UserID
                        WHERE CM.CreatedByUId = @UserID
                            OR CM.CreatedByUId IN
                            (
                                SELECT UserID FROM Users WHERE CreatedUserID = @UserID
                            )
                            OR CM.CompanyID IN
                            (
                                SELECT CompanyID FROM Users WHERE UserID = @UserID
                            );";

                using (var con = new SqlConnection(connectionString))
                {
                    var companies = await con.QueryAsync(query, new { UserID = userId });

                    if (companies != null && companies.Any())
                    {
                        return Ok(new
                        {
                            success = true,
                            data = companies
                        });
                    }

                    return NotFound(new { success = false, message = "No companies found" });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // NEW API: Get Today's Present/Absent Employees by Company (Using Users Table)
        public async Task<IActionResult> GETTODAYPRESENTBYCOMPANY(int companyId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                DateTime today = DateTime.Today;

                // Query to get ALL users for this company with today's attendance status
                string query = @"
                    SELECT 
                        u.UserID,
                        u.FullName as UserName,
                        u.EmploymentType,
                        u.Designation,
                        CASE 
                            WHEN a.UserID IS NOT NULL THEN 'Present'
                            ELSE 'Absent'
                        END as Status,
                        a.CheckInTime,
                        a.CheckOutTime,
                        a.CheckInLocation,
                        a.LateMin,
                        a.EarlyMin,
                        a.PostingDate
                    FROM [Users] u
                    LEFT JOIN (
                        -- Get today's attendance for each user
                        SELECT 
                            UserID,
                            MIN(CASE WHEN Type = 'I' THEN Time END) as CheckInTime,
                            MAX(CASE WHEN Type = 'O' THEN Time END) as CheckOutTime,
                            MAX(CASE WHEN Type = 'I' THEN Location END) as CheckInLocation,
                            SUM(CASE WHEN Type = 'I' THEN ISNULL(LateMin, 0) ELSE 0 END) as LateMin,
                            SUM(CASE WHEN Type = 'I' THEN ISNULL(EarlyMin, 0) ELSE 0 END) as EarlyMin,
                            PostingDate
                        FROM [ManualAttendancePunch]
                        WHERE CompanyID = @CompanyID
                        AND PostingDate = @TodayDate
                        GROUP BY UserID, PostingDate
                    ) a ON u.UserID = a.UserID
                    WHERE u.CompanyID = @CompanyID
                    AND u.IsActive = 1
                    ORDER BY u.FullName";

                using (var con = new SqlConnection(connectionString))
                {
                    var allEmployees = await con.QueryAsync(query, new
                    {
                        CompanyID = companyId,
                        TodayDate = today
                    });

                    if (allEmployees == null || !allEmployees.Any())
                    {
                        return Ok(new
                        {
                            success = true,
                            presentEmployees = new List<object>(),
                            absentEmployees = new List<object>(),
                            totalEmployees = 0,
                            presentCount = 0,
                            absentCount = 0,
                            date = today.ToString("dd-MM-yyyy"),
                            dayName = today.ToString("dddd"),
                            message = "No employees found for this company"
                        });
                    }

                    // Separate present and absent employees
                    var presentEmployees = allEmployees.Where(e => e.Status == "Present").ToList();
                    var absentEmployees = allEmployees.Where(e => e.Status == "Absent").ToList();

                    return Ok(new
                    {
                        success = true,
                        presentEmployees = presentEmployees ?? new List<object>(),
                        absentEmployees = absentEmployees ?? new List<object>(),
                        totalEmployees = allEmployees.Count(),
                        presentCount = presentEmployees.Count(),
                        absentCount = absentEmployees.Count(),
                        date = today.ToString("dd-MM-yyyy"),
                        dayName = today.ToString("dddd")
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // Alternative API if you need to get data for a date range
        public async Task<IActionResult> GETATTENDANCEBYDATE(int companyId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                DateTime startDate = fromDate ?? DateTime.Today;
                DateTime endDate = toDate ?? DateTime.Today;

                string query = @"
                    SELECT 
                        u.UserID,
                        u.FullName as UserName,
                        u.EmploymentType,
                        u.Designation,
                        a.PostingDate,
                        CASE 
                            WHEN a.UserID IS NOT NULL THEN 'Present'
                            ELSE 'Absent'
                        END as Status,
                        a.CheckInTime,
                        a.CheckOutTime,
                        a.CheckInLocation,
                        a.LateMin,
                        a.EarlyMin
                    FROM [Users] u
                    LEFT JOIN (
                        SELECT 
                            UserID,
                            PostingDate,
                            MIN(CASE WHEN Type = 'I' THEN Time END) as CheckInTime,
                            MAX(CASE WHEN Type = 'O' THEN Time END) as CheckOutTime,
                            MAX(CASE WHEN Type = 'I' THEN Location END) as CheckInLocation,
                            SUM(CASE WHEN Type = 'I' THEN ISNULL(LateMin, 0) ELSE 0 END) as LateMin,
                            SUM(CASE WHEN Type = 'I' THEN ISNULL(EarlyMin, 0) ELSE 0 END) as EarlyMin
                        FROM [ManualAttendancePunch]
                        WHERE CompanyID = @CompanyID
                        AND PostingDate BETWEEN @StartDate AND @EndDate
                        GROUP BY UserID, PostingDate
                    ) a ON u.UserID = a.UserID AND a.PostingDate = dates.Date
                    CROSS APPLY (
                        SELECT DISTINCT PostingDate as Date
                        FROM [ManualAttendancePunch]
                        WHERE CompanyID = @CompanyID
                        AND PostingDate BETWEEN @StartDate AND @EndDate
                    ) dates
                    WHERE u.CompanyID = @CompanyID
                    AND u.IsActive = 1
                    ORDER BY u.FullName, dates.Date";

                using (var con = new SqlConnection(connectionString))
                {
                    var attendance = await con.QueryAsync(query, new
                    {
                        CompanyID = companyId,
                        StartDate = startDate,
                        EndDate = endDate
                    });

                    return Ok(new
                    {
                        success = true,
                        data = attendance ?? new List<object>(),
                        totalRecords = attendance?.Count() ?? 0,
                        fromDate = startDate.ToString("dd-MM-yyyy"),
                        toDate = endDate.ToString("dd-MM-yyyy")
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // OLD API - Keep for backward compatibility if needed
        public async Task<IActionResult> GETATTENDANCEBYCOMPANY(int companyId, DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");

                string query = @"
                    SELECT 
                        CompanyID,
                        MPunchID,
                        UserID,
                        UserName,
                        Time,
                        Photo,
                        Location,
                        latitude,
                        longitude,
                        Type,
                        CreatedOn,
                        PostingDate,
                        Flag,
                        EarlyMin,
                        LateMin
                    FROM [ManualAttendancePunch]
                    WHERE CompanyID = @CompanyID
                    AND (@StartDate IS NULL OR PostingDate >= @StartDate)
                    AND (@EndDate IS NULL OR PostingDate <= @EndDate)
                    ORDER BY UserID, PostingDate, Time";

                using (var con = new SqlConnection(connectionString))
                {
                    var attendance = await con.QueryAsync(query, new
                    {
                        CompanyID = companyId,
                        StartDate = startDate,
                        EndDate = endDate
                    });

                    if (attendance == null || !attendance.Any())
                    {
                        return Ok(new
                        {
                            success = true,
                            data = new List<object>(),
                            totalRecords = 0,
                            message = "No attendance records found"
                        });
                    }

                    return Ok(new
                    {
                        success = true,
                        data = attendance,
                        totalRecords = attendance.Count()
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}