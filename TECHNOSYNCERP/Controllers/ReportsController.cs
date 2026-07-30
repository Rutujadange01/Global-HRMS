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
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using TECHNOSYNCERP.Models;
using static TECHNOSYNCERP.Controllers.EmployeeController;
namespace TECHNOSYNCERP.Controllers
{
    public class ReportsController : Controller
    {
        private readonly IConfiguration _configuration;
        public ReportsController(ILogger<ReportsController> logger, IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [MenuAuthorize("ATM")]
        public IActionResult AttendanceMonthly()
        {

            return View();
        }
        [MenuAuthorize("ATD")]
        public IActionResult AttendanceDaily()
        {

            return View();
        }
        public async Task<IActionResult> AllUERSATTENCE(string PunchDate, string CompanyIDs = null)
        {
            int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
            try
            {
                // Validate PunchDate
                if (string.IsNullOrEmpty(PunchDate))
                {
                    return BadRequest(new { error = "PunchDate is required" });
                }

                string connectionString = _configuration.GetConnectionString("ErpConnection");
                string query = "GET_AdminPunchRecordReport";
                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.CommandTimeout = 300;

                        // Add parameters
                        cmd.Parameters.AddWithValue("@PunchDate", PunchDate);
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        // Handle CompanyIDs parameter - comma-separated string or null/empty for all companies
                        if (!string.IsNullOrWhiteSpace(CompanyIDs))
                        {
                            // Validate that the string contains only numbers and commas
                            var isValid = CompanyIDs.Split(',')
                                .All(id => int.TryParse(id.Trim(), out _));

                            if (!isValid)
                            {
                                return BadRequest(new { error = "Invalid CompanyIDs format. Expected comma-separated integers." });
                            }

                            cmd.Parameters.AddWithValue("@CompanyIDs", CompanyIDs.Trim());
                        }
                        else
                        {
                            // For all companies, pass DBNull
                            cmd.Parameters.AddWithValue("@CompanyIDs", DBNull.Value);
                        }

                        await using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            // Get column names first
                            var columnNames = Enumerable.Range(0, rdr.FieldCount)
                                .Select(i => rdr.GetName(i))
                                .ToList();

                            while (await rdr.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();
                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    string columnName = columnNames[i];
                                    if (await rdr.IsDBNullAsync(i))
                                    {
                                        row[columnName] = "";
                                        continue;
                                    }
                                    object value = rdr.GetValue(i);
                                    // Handle different data types
                                    if (value is DateTime dateValue)
                                    {
                                        row[columnName] = dateValue.ToString("dd/MM/yyyy");
                                    }
                                    else if (value is TimeSpan timeValue)
                                    {
                                        row[columnName] = timeValue.ToString(@"hh\:mm");
                                    }
                                    else if (value is decimal decValue)
                                    {
                                        // Handle decimal values
                                        row[columnName] = decValue.ToString("F2");
                                    }
                                    else
                                    {
                                        row[columnName] = value.ToString();
                                    }
                                }
                                dataList.Add(row);
                            }
                        }
                    }
                }

                // Return empty array if no data, not null
                if (dataList == null || dataList.Count == 0)
                {
                    return Json(new List<Dictionary<string, object>>());
                }

                return Json(dataList);
            }
            catch (SqlException sqlEx)
            {
                return StatusCode(500, new { error = "Database error occurred", details = sqlEx.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
        public async Task<IActionResult> AllUERSATTENCEMONTHLY(string year, string month, int companyId)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                string query = "SP_MonthlyAttendance_WithDayHeader";

                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();

                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.CommandTimeout = 300;

                        cmd.Parameters.AddWithValue("@Year", year);
                        cmd.Parameters.AddWithValue("@Month", month);
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);

                        await using (var rdr = await cmd.ExecuteReaderAsync())
                        {
                            while (await rdr.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();

                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    var value = rdr.IsDBNull(i) ? "" : rdr.GetValue(i);
                                    row[rdr.GetName(i)] = value;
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
        public async Task<IActionResult> GET_MisspunchReport(string FromDate, string ToDate)
        {
            try
            {
                int userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));
                string connectionString = _configuration.GetConnectionString("ErpConnection");
                string query = "GET_MisspunchReport";
                var dataList = new List<Dictionary<string, object>>();

                await using (var con = new SqlConnection(connectionString))
                {
                    await con.OpenAsync();
                    await using (var cmd = new SqlCommand(query, con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@FromDate", FromDate);
                        cmd.Parameters.AddWithValue("@ToDate", ToDate);
                        cmd.Parameters.AddWithValue("@UserID", userId);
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

    }
}
