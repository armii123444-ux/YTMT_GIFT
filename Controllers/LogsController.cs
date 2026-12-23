using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Globalization;
using YTMT_GIFT.Component;
namespace YTMT_GIFT.Controllers
{
    public class LogsController : Controller
    {
        private readonly IConfiguration _configuration;

        public LogsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET api/logs/fetch?dateFrom=2026-12-01&dateTo=2026-12-23&header=Sync%20Staff&keyword=error
        [HttpGet("api/logs/fetch")]
        public async Task<IActionResult> FetchLogs(string? dateFrom, string? dateTo, string? header, string? keyword)
        {
            try
            {
                DateTime? from = ParseDate(dateFrom);
                DateTime? to   = ParseDate(dateTo);

                if (from.HasValue && to.HasValue && from > to)
                    (from, to) = (to, from);   // ถ้าใส่วันที่สลับกัน ให้สลับให้อัตโนมัติ

                var list = await LogsBuilder.fetchLogsBuilder(from, to, header, keyword, _configuration);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // GET api/logs/headers
        [HttpGet("api/logs/headers")]
        public async Task<IActionResult> FetchHeaders()
        {
            try
            {
                var list = await LogsBuilder.fetchLogHeadersBuilder(_configuration);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // รับวันที่รูปแบบ yyyy-MM-dd จาก <input type="date"> ใช้ InvariantCulture กันปัญหาปี พ.ศ.
        private static DateTime? ParseDate(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                          DateTimeStyles.None, out var d) ? d : null;
        }
    }
}