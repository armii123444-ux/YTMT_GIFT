using Microsoft.AspNetCore.Mvc;
using YTMT_GIFT.Component;
using YTMT_GIFT.Models;

namespace YTMT_GIFT.Controllers
{
    public class EmployeeController : Controller
    { 
        IConfiguration _configuration;
        ILogger<EmployeeController> _logger;

        public EmployeeController(IConfiguration configuration, ILogger<EmployeeController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public IActionResult Employee()
        {
            return View();
        }

        [HttpGet("api/emp/fetchEmp")]
        public async Task<IActionResult> FetchEmp(int active)
        {
            try
            {
                var result = await EmployeeBuilder.fetchEmpBuilder(active, _configuration);
                return StatusCode(200, Json(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching employees");
                return StatusCode(500, new {error = ex.Message });
            }
        }

    }
}