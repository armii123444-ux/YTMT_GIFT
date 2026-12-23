using Microsoft.AspNetCore.Mvc;
using YTMT_GIFT.Component;

namespace YTMT_GIFT.Controllers
{
    public class ReportController : Controller
    {
        private readonly IConfiguration _configuration;

        public ReportController(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        public IActionResult Report()
        {
            return View();
        }

        [HttpGet("api/report/events")]
        public async Task<IActionResult> GetReportEvents(int year, int? month)
        {
            try
            {
                return Ok(await ReportBuilder.fetchReportEventOptionsBuilder(year, month, _configuration));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("api/report/data")]
        public async Task<IActionResult> GetReportData(int year, int? month, int? eventId)
        {
            try
            {
                return Ok(await ReportBuilder.fetchReportDataBuilder(year, month, eventId, _configuration));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}