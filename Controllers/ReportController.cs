using Microsoft.AspNetCore.Mvc;
using YTMT_GIFT.Component;
using System.Globalization;
using System.IO;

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

        [HttpGet("api/report/export")]
        public async Task<IActionResult> ExportReport(int year, int month, int? eventId)
        {
            try
            {
                // ใช้ builder ตัวเดียวกับ api/report/data
                var data = await ReportBuilder.fetchReportDataBuilder(year, month, eventId, _configuration);

                string? eventName = eventId.HasValue
                    ? data.Events?.FirstOrDefault(e => e.Id == eventId.Value)?.Name
                    : null;

                var bytes = ReportExcelBuilder.Build(data, year, month, eventName);

                var safe = string.Concat((eventName ?? "All").Split(Path.GetInvalidFileNameChars())).Trim();
                if (safe.Length > 50) safe = safe[..50];
                var fileName = $"Report_{year}{month:00}_{safe}_{DateTime.Now.ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture)}.xlsx";

                return File(bytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}