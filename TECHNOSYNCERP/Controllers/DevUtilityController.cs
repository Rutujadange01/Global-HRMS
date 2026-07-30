using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;
using System.Security.Claims;
using TECHNOSYNCERP.Models;
using static TECHNOSYNCERP.Controllers.EmployeeController;

namespace TECHNOSYNCERP.Controllers
{
    public class DevUtilityController : Controller
    {
        private readonly IConfiguration _configuration;
        public DevUtilityController(ILogger<DevUtilityController> logger, IConfiguration configuration)
        {
            _configuration = configuration;
        }
        [Authorize]

        [MenuAuthorize("MC")]
        public IActionResult MenuCreation()
        {
            // Check if user is authenticated using Claims instead of Session
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!string.IsNullOrEmpty(userId))
            {
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Home"); // Or your Dashboard controller
            }
        }

        [MenuAuthorize("MU")]
        public async Task<IActionResult> MenuAuth()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!string.IsNullOrEmpty(userId))
            {
                // Send UserID to the view
                ViewBag.UserID = userId;
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }
        public async Task<IActionResult> GETMENU()
        {
            var connStr = _configuration.GetConnectionString("ErpConnection");
            var menuList = new List<Dictionary<string, string>>();
            string query = "SELECT * FROM Menu";

            try
            {
                await using var con = new SqlConnection(connStr);
                await con.OpenAsync();

                await using var cmd = new SqlCommand(query, con);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var obj = new Dictionary<string, string>();
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        obj[reader.GetName(i)] = await reader.IsDBNullAsync(i) ? "" : reader.GetValue(i)?.ToString();
                    }
                    menuList.Add(obj);
                }

                return Json(menuList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        public async Task<IActionResult> GETUSERS()
        {
            var connStr = _configuration.GetConnectionString("ErpConnection");
            List<Dictionary<string, string>> list = new();

            try
            {
                string role = User.FindFirst(ClaimTypes.Role)?.Value;

                await using (var con = new SqlConnection(connStr))
                {
                    string query;
                     query = @" SELECT * FROM [Users]";
                    
                    await using (var cmd = new SqlCommand(query, con))
                    {
                        await con.OpenAsync();

                        await using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var obj = new Dictionary<string, string>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    obj[reader.GetName(i)] = reader.GetValue(i)?.ToString() ?? "";
                                }
                                list.Add(obj);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                return Json(new { success = false, message = "Database error: " + ex.Message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Unexpected error: " + ex.Message });
            }

            return Json(list);
        }


        public async Task<IActionResult> GetUsersAuth(string userId)
        {
            var connStr = _configuration.GetConnectionString("ErpConnection");
            var resultList = new List<Dictionary<string, string>>();

            string role = User.FindFirst(ClaimTypes.Role)?.Value;
            string query;
             query = @"
                  SELECT 
                T2.MenuName,
                T2.MenuID, 
                T2.ParentID, 
                T2.Controller, 
                T2.Action, 
                T2.Icon, 
                T2.MenuOrderID,
                T1.Username, 
                T1.Role, 
                COALESCE(T0.Auth, 'N') AS Auth
            FROM Menu T2
            LEFT JOIN MenuAuth T0 
                ON T0.MenuId = T2.MenuId 
                AND T0.UserID = @UserID
            LEFT JOIN Users T1 
                ON T0.UserID = T1.UserID";
            try
            {
                await using var con = new SqlConnection(connStr);
                await con.OpenAsync();

                await using var cmd = new SqlCommand(query, con);
                cmd.Parameters.Add("@UserID", SqlDbType.NVarChar).Value = userId;

                await using var rdr = await cmd.ExecuteReaderAsync();

                while (await rdr.ReadAsync())
                {
                    var dict = new Dictionary<string, string>();
                    for (int i = 0; i < rdr.FieldCount; i++)
                    {
                        dict[rdr.GetName(i)] = await rdr.IsDBNullAsync(i)
                            ? null
                            : rdr[i]?.ToString();
                    }
                    resultList.Add(dict);
                }

                return Json(resultList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }


        [HttpPost]
        public async Task<IActionResult> UPDATEMENU([FromBody] MenuList data)
        {
            var connStr = _configuration.GetConnectionString("ErpConnection");

            await using var con = new SqlConnection(connStr);
            await con.OpenAsync();
            await using var transaction = await con.BeginTransactionAsync();

            try
            {
                foreach (var item in data.Menus)
                {
                    if (string.IsNullOrEmpty(item.MenuID))
                    {
                        // Insert new menu
                        var insertQuery = @"
                    INSERT INTO [Menu] 
                    ([MenuOrderID], [MenuName], [ObjType], [ParentID], [Controller], [Action], [Icon], [IsActive], [Role]) 
                    VALUES 
                    (@MenuOrderID, @MenuName, @ObjType, @ParentID, @Controller, @Action, @Icon, @IsActive, @Role)";

                        await using var cmd = new SqlCommand(insertQuery, con, (SqlTransaction)transaction);
                        cmd.Parameters.AddWithValue("@MenuOrderID", item.MenuOrderID);
                        cmd.Parameters.AddWithValue("@MenuName", (object)item.MenuName ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@ObjType", (object)item.ObjType ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@ParentID", (object)item.ParentID ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Controller", (object)item.Controller ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Action", (object)item.Action ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Icon", (object)item.Icon ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@IsActive", item.IsActive);
                        cmd.Parameters.AddWithValue("@Role", item.Role);

                        await cmd.ExecuteNonQueryAsync();
                    }
                    else
                    {
                        // Update existing menu
                        var updateQuery = @"
                    UPDATE [Menu] SET 
                        [MenuOrderID] = @MenuOrderID,
                        [MenuName] = @MenuName,
                        [ObjType] = @ObjType,
                        [ParentID] = @ParentID,
                        [Controller] = @Controller,
                        [Action] = @Action,
                        [Icon] = @Icon,
                        [IsActive] = @IsActive,
                        [Role] = @Role
                    WHERE MenuID = @MenuID";

                        await using var cmd = new SqlCommand(updateQuery, con, (SqlTransaction)transaction);
                        cmd.Parameters.AddWithValue("@MenuOrderID", item.MenuOrderID);
                        cmd.Parameters.AddWithValue("@MenuName", (object)item.MenuName ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@ObjType", (object)item.ObjType ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@ParentID", (object)item.ParentID ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Controller", (object)item.Controller ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Action", (object)item.Action ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Icon", (object)item.Icon ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@IsActive", item.IsActive);
                        cmd.Parameters.AddWithValue("@Role", item.Role);
                        cmd.Parameters.AddWithValue("@MenuID", item.MenuID);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                await transaction.CommitAsync();
                return Json(new { success = true, message = "Menu updated successfully." });
            }
            catch (SqlException ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Database error: " + ex.Message });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Unexpected error: " + ex.Message });
            }
        }
        #region
        public async Task<IActionResult> SAVEAUTH([FromBody] Auth model)
        {
            if (model == null || model.Data == null)
            {
                return Json(new { success = false, message = "Invalid data" });
            }

            var connStr = _configuration.GetConnectionString("ErpConnection");

            await using (var con = new SqlConnection(connStr))
            {
                await con.OpenAsync();

                await using (var transaction = await con.BeginTransactionAsync())
                {
                    var deleteQuery = @"DELETE FROM MenuAuth WHERE UserID = @UserId";

                    try
                    {
                        // Delete existing records
                        await using (var cmd = new SqlCommand(deleteQuery, con, (SqlTransaction)transaction))
                        {
                            cmd.Parameters.AddWithValue("@UserId", model.UserId ?? (object)DBNull.Value);
                            await cmd.ExecuteNonQueryAsync();
                        }

                        // Insert new records
                        foreach (var item in model.Data)
                        {
                            if (!string.IsNullOrEmpty(item.MenuId))
                            {
                                var insertQuery = @"
                            INSERT INTO [MenuAuth] 
                            ([MenuID], [UserID], [Auth]) 
                            VALUES 
                            (@MenuID, @UserID, @Auth)";

                                await using (var cmd = new SqlCommand(insertQuery, con, (SqlTransaction)transaction))
                                {
                                    cmd.Parameters.AddWithValue("@MenuID", (object)item.MenuId ?? DBNull.Value);
                                    cmd.Parameters.AddWithValue("@UserID", (object)model.UserId ?? DBNull.Value);
                                    cmd.Parameters.AddWithValue("@Auth", (object)item.Auth ?? DBNull.Value);

                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }
                        }

                        await transaction.CommitAsync();
                        return Json(new { success = true, message = "Authorization saved successfully." });
                    }
                    catch (SqlException ex)
                    {
                        await transaction.RollbackAsync();
                        return Json(new { success = false, message = "Database error: " + ex.Message });
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        return Json(new { success = false, message = "Unexpected error: " + ex.Message });
                    }
                }
            }
        }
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
        #endregion


    }
}
