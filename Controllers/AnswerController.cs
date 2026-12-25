using Microsoft.AspNetCore.Mvc; 
using YTMT_GIFT.Component;
namespace YTMT_GIFT.Controllers
{
    public class AnswerController: Controller
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _configuration;

        public AnswerController(IHttpClientFactory httpFactory, IConfiguration configuration)
        {
            _httpFactory = httpFactory;
            _configuration = configuration;
        }
        public IActionResult Answer()
        {
            return View();
        }

        [HttpGet("api/answer/events")]
        public async Task<IActionResult> GetAnswerEvents()
        {
            try
            {
                var list = await AnswerBuilder.fetchAnswerEventsBuilder(_configuration);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("api/answer/detail")]
        public async Task<IActionResult> GetAnswerDetail(int eventId)
        {
            if (eventId <= 0) return BadRequest(new { message = "eventId ไม่ถูกต้อง" });
            try
            {
                var data = await AnswerBuilder.fetchAnswerDetailBuilder(eventId, _configuration);
                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("api/answer/syncregister")]
        [HttpPost("api/answer/syncregister")]
        public async Task<IActionResult> SyncRegister()
        {
            var recBy = HttpContext.Session.GetString("HR_EMP_ID") ?? "SYSTEM";
            var result = await AnswerBuilder.SyncAllFromCloudBuilder(recBy, _httpFactory, _configuration);
            return StatusCode(result.Success ? 200 : 500, result);
        }

        // GET api/answer/export?eventId=1&shift=A&status=2
        [HttpGet("api/answer/export")]
        public async Task<IActionResult> ExportAnswer(int eventId, string? shift, string? status)
        {
            try
            {
                var events = await AnswerBuilder.fetchAnswerEventsBuilder(_configuration);
                var ev = events.FirstOrDefault(e => e.Id == eventId);
                if (ev == null) return NotFound(new { message = "ไม่พบกิจกรรม" });

                var detail = await AnswerBuilder.fetchAnswerDetailBuilder(eventId, _configuration);
                var bytes = AnswerExcelBuilder.Build(ev.Name ?? $"Event {eventId}", detail, shift, status);

                var safeName = string.Concat((ev.Name ?? "Event").Split(Path.GetInvalidFileNameChars()));
                var fileName = $"Answer_{safeName}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

                return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}