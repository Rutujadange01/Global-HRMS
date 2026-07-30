using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Data.SqlClient;
using System.Security.Claims;
using System.Text;

namespace TECHNOSYNCERP.Controllers
{
    public class LayoutController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<LayoutController> _logger;
        private readonly string _baseUrl;

        public LayoutController(ILogger<LayoutController> logger, IConfiguration configuration)
        {
            _configuration = configuration;
            _logger = logger;
            _baseUrl = configuration["ConnectionStrings:baseUrl"];
        }

        [HttpPost]
        private async Task<object> ExecuteScalarAsync(string query, Dictionary<string, object> parameters)
        {
            using (var connection = new SqlConnection(_configuration.GetConnectionString("ErpConnection")))
            {
                await connection.OpenAsync();

                using (var command = new SqlCommand(query, connection))
                {
                    foreach (var param in parameters)
                    {
                        command.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                    }

                    return await command.ExecuteScalarAsync();
                }
            }
        }

        [HttpPost]
        public async Task<IActionResult> GenerateLayout([FromBody] LayoutRequest request)
        {
            try
            {
                string CompanyID = User.FindFirstValue("CompanyID");
                // Validation (UNCHANGED)
                if (request == null)
                    return BadRequest(new { success = false, message = "Request body cannot be empty" });

                if (string.IsNullOrEmpty(request.Year))
                    return BadRequest(new { success = false, message = "Year is required" });

                if (string.IsNullOrEmpty(request.Months))
                    return BadRequest(new { success = false, message = "Months is required" });

                if (string.IsNullOrEmpty(CompanyID))
                    return BadRequest(new { success = false, message = "CompanyID not found in claims" });

                if (string.IsNullOrEmpty(request.userId))
                    return BadRequest(new { success = false, message = "userId is required" });

                // ✅ Step 1: Get Payroll Type
                string payrollTypeQuery = @"SELECT EPayrollType FROM Users WHERE UserID = @userId";

                var payrollTypeResult = await ExecuteScalarAsync(
                    payrollTypeQuery,
                    new Dictionary<string, object>
                    {
                        { "@userId", request.userId }
                    });

                string payrollType = payrollTypeResult?.ToString();

                // ✅ Step 2: Determine which API endpoint to call and which LoadFileName to use
                string apiEndpoint;
                string loadFileName;

                if (payrollType == "NC")
                {
                    // NC users call Gen_LayoutNC with NonComplianceSlip.rpt
                    apiEndpoint = "api/Gen_Layout";
                    loadFileName = "NonCompilanceSlip.rpt"; 
                }
                else
                {
                    // Regular users call Gen_Layout with HRSYNC.rpt
                    apiEndpoint = "api/Gen_Layout";
                    loadFileName = "HRSYNC.rpt";  
                }

                // ✅ Payload (UNCHANGED - same structure for both APIs)
                var requestPayload = new
                {
                    CompanyID = CompanyID,
                    UserID = request.userId,
                    Month = request.Months,
                    Year = request.Year,
                    LoadFileName = loadFileName,
                    FileName = $"SalarySlip_{request.userId}_{request.Year}_{request.Months}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf"
                };

                using (var client = CreateHttpClient())
                {
                    var jsonContent = new StringContent(
                        JsonConvert.SerializeObject(requestPayload),
                        Encoding.UTF8,
                        "application/json"
                    );

                    // ✅ Call the appropriate API dynamically
                    _logger.LogInformation($"Calling {apiEndpoint} for UserID: {request.userId}, PayrollType: {payrollType}");
                    _logger.LogInformation($"Base URL: {_baseUrl}");
                    _logger.LogInformation($"Full URL: {_baseUrl}{apiEndpoint}");

                    HttpResponseMessage response = await client.PostAsync(apiEndpoint, jsonContent);
                    string responseContent = await response.Content.ReadAsStringAsync();

                    _logger.LogInformation($"API Response Status: {response.StatusCode}");
                    _logger.LogInformation($"API Response Content: {responseContent}");

                    if (!response.IsSuccessStatusCode)
                    {
                        return StatusCode((int)response.StatusCode,
                            new { success = false, message = $"API Error: {responseContent}" });
                    }

                    var apiResponse = JsonConvert.DeserializeObject<dynamic>(responseContent);

                    if (apiResponse?.success == false)
                    {
                        string msg = apiResponse.message != null
                            ? apiResponse.message.ToString()
                            : "Unknown error from layout API.";

                        return StatusCode(500, new { success = false, message = msg });
                    }

                    string base64Pdf = apiResponse?.base64Pdf?.ToString();
                    string fileName = apiResponse?.fileName?.ToString();

                    if (string.IsNullOrEmpty(base64Pdf))
                    {
                        return StatusCode(500,
                            new { success = false, message = "Layout API returned success but no PDF content." });
                    }

                    return Ok(new { success = true, pdf = base64Pdf, fileName = fileName });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating layout");

                return StatusCode(500, new
                {
                    success = false,
                    message = $"An error occurred while generating the layout. Details: {ex.Message}"
                });
            }
        }

        private HttpClient CreateHttpClient()
        {
            // Use the specific API URL from configuration
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true
            };
            var client = new HttpClient(handler)
            {
                BaseAddress = new Uri(_baseUrl),
                Timeout = TimeSpan.FromMinutes(5) // Add timeout for report generation
            };
            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(
                new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
            return client;
        }
    }

    // Request Model
    public class LayoutRequest
    {
        public string Year { get; set; }
        public string Months { get; set; }
        public string companyId { get; set; }
        public string userId { get; set; }
    }
}