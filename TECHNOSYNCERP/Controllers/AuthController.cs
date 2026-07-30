using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Transactions;
using TECHNOSYNCERP.Models;
using static TECHNOSYNCERP.Controllers.EmployeeController;

namespace TECHNOSYNCERP.Controllers
{
    public class AuthController : Controller
    {
        private readonly IConfiguration _configuration;
        public AuthController(ILogger<AuthController> logger, IConfiguration configuration)
        {
            _configuration = configuration;
        }
        public async Task<IActionResult> GETBTNAUTH1(string objtype)
        {
            try
            {
                string ConnectionString = _configuration.GetConnectionString("ErpConnection");
                string Query = @$"SELECT * 
                          FROM BtnAuth T0
                          INNER JOIN Btn T1 ON T1.BtnID = T0.BtnID
                          WHERE T0.ObjType = @ObjType 
                            AND T0.UserID = @UserID";

                List<Dictionary<string, object>> dataList = new List<Dictionary<string, object>>();

                using (SqlConnection con = new SqlConnection(ConnectionString))
                {
                    using (SqlCommand cmd = new SqlCommand(Query, con))
                    {
                        cmd.Parameters.AddWithValue("@ObjType", objtype ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@UserID", HttpContext.Session.GetString("UserID") ?? (object)DBNull.Value);

                        await con.OpenAsync();
                        cmd.CommandTimeout = 300;

                        using (SqlDataReader rdr = await cmd.ExecuteReaderAsync())
                        {
                            while (await rdr.ReadAsync())
                            {
                                Dictionary<string, object> row = new Dictionary<string, object>();
                                for (int i = 0; i < rdr.FieldCount; i++)
                                {
                                    string columnName = rdr.GetName(i);
                                    object? value = await rdr.IsDBNullAsync(i) ? "" : rdr.GetValue(i);

                                    // Convert DATE values to string format without time
                                    if (value is DateTime dateValue && dateValue.TimeOfDay == TimeSpan.Zero)
                                    {
                                        row[columnName] = dateValue.ToString("dd/MM/yyyy");
                                    }
                                    else
                                    {
                                        row[columnName] = value!;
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
                return StatusCode(500, ex.Message.ToString());
            }
        }
     
        public async Task<IActionResult> Users()
        {
            if (HttpContext.Session.GetString("UserID") != "")
            {
                ViewBag.BtnAuth = null;
                var responce = await GETBTNAUTH1("USER");
                if (responce is JsonResult jsonResult && jsonResult.Value is List<Dictionary<string, object>> dataList)
                {
                    if (dataList.Count > 0)
                    {
                        ViewBag.BtnAuth = dataList;
                    }
                }
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }
        
        public async Task<IActionResult> MenuAuth()
        {
            var userId = HttpContext.Session.GetString("UserID");
            if (HttpContext.Session.GetString("UserID") != "")
            {
                ViewBag.BtnAuth = null;
                var responce = await GETBTNAUTH1("MA");
                if (responce is JsonResult jsonResult && jsonResult.Value is List<Dictionary<string, object>> dataList)
                {
                    if (dataList.Count > 0)
                    {
                        ViewBag.UserID = userId;

                        ViewBag.BtnAuth = dataList;
                    }
                }
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }
       
        public IActionResult ButtonAuth()
        {
            var userId = HttpContext.Session.GetString("UserID");

            if (!string.IsNullOrEmpty(userId))
            {
                // Pass the session UserID to the view via ViewBag
                ViewBag.UserID = userId;
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }
     
        [HttpPost]
       
        public async Task<IActionResult> DeleteMenu([FromBody] Menu data)
        {
            if (string.IsNullOrEmpty(data.MenuID))
                return Json(new { success = false, message = "Menu ID is required for deletion." });

            var connStr = _configuration.GetConnectionString("ErpConnection");
            await using var con = new SqlConnection(connStr);
            await con.OpenAsync();
            await using var transaction = await con.BeginTransactionAsync();

            try
            {
                var deleteQuery = @"
            DELETE FROM MenuAuth WHERE MenuID = @MenuID;
            DELETE FROM [Menu] WHERE MenuID = @MenuID;
            DELETE FROM [Menu] WHERE ParentID = @MenuID;";

                await using var cmd = new SqlCommand(deleteQuery, con, (SqlTransaction)transaction);
                cmd.Parameters.AddWithValue("@MenuID", data.MenuID);

                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    await transaction.RollbackAsync();
                    return Json(new { success = false, message = "No Menu found with the specified ID." });
                }

                await transaction.CommitAsync();
                return Json(new { success = true, message = "Menu deleted successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = ex.Message });
            }
        }



    }
}
