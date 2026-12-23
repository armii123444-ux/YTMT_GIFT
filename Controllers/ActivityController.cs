using Microsoft.AspNetCore.Mvc;
using YTMT_GIFT.Component;
using YTMT_GIFT.Models;
using QRCoder;


namespace YTMT_GIFT.Controllers
{
    public class ActivityController : Controller
    {
        private readonly ILogger<ActivityController> _logger;
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _configuration;

        public ActivityController(ILogger<ActivityController> logger, IConfiguration configuration, IHttpClientFactory httpFactory)
        {
            _logger = logger;
            _configuration = configuration;
            _httpFactory = httpFactory;
        }

        public IActionResult Activity()
        {
            return View();
        }

        private static string? ValidateActivity(AddActivityModel model)
        {
            if (string.IsNullOrWhiteSpace(model.EVENT_NAME)) return "กรุณากรอกชื่อกิจกรรม";
            if (model.Schedules.Count == 0 || model.Schedules.Any(s => s.SHIFT_WORK == null || s.SCHEDULE_DATE == null))
                return "กรุณาเลือกวันที่ให้ครบทุกกะ";
            if (model.Schedules.Any(s => string.IsNullOrWhiteSpace(s.START_TIME) || string.IsNullOrWhiteSpace(s.END_TIME)))
                return "กรุณากรอกเวลาเริ่ม-สิ้นสุดให้ครบทุกกะ";
            if (model.Questions.Any(q => string.IsNullOrWhiteSpace(q.QUESTION) || (q.SIZE_DIGITS ?? 0) < 1))
                return "กรุณากรอกคำถามและจำนวนตัวอักษรให้ถูกต้อง";
            return null;
        }

        [HttpGet("api/activity/fetchData")]
        public async Task<IActionResult> __fetchDataController()
        {
            try
            {
                var result = await ActivityBuilder.__fetchDataBuild(_configuration);
                return StatusCode(200, Json(result));
                
            }catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("api/activity/fetchshift")]
        public async Task<IActionResult> FetchShift()
        {
            try
            {
                var result = await ActivityBuilder.GetShiftBuild(_configuration);
                return StatusCode(200, Json(result));
                
            }catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }


        [HttpGet("api/activity/fetchMaster")]
        public async Task<IActionResult> __fetchMaster(int flag)
        {
            try
            {
                var result = await ActivityBuilder.__fetchMasterBuild(flag, _configuration);
                return StatusCode(200, Json(result));
                
            }catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("api/activity/addactivity")]
        public async Task<IActionResult> AddActivity([FromForm] AddActivityModel model)
        {
            const string LOG_HEADER = "ACTIVITY";
            const string LOG_LINK   = "api/activity/addactivity";

            try
            {

                var err = ValidateActivity(model);
                if (err != null) return BadRequest(new { error = err });

                // if (string.IsNullOrWhiteSpace(model.EVENT_NAME))
                //     return BadRequest(new { error = "กรุณากรอกชื่อกิจกรรม" });

                // if (model.Schedules.Count == 0 || model.Schedules.Any(s => s.SHIFT_WORK == null || s.SCHEDULE_DATE == null))
                //     return BadRequest(new { error = "กรุณาเลือกวันที่ให้ครบทุกกะ" });

                // if (model.Schedules.Any(s => string.IsNullOrWhiteSpace(s.START_TIME) || string.IsNullOrWhiteSpace(s.END_TIME)))
                //     return BadRequest(new { error = "กรุณากรอกเวลาเริ่ม-สิ้นสุดให้ครบทุกกะ" });

                // if (model.Questions.Any(q => string.IsNullOrWhiteSpace(q.QUESTION) || (q.SIZE_DIGITS ?? 0) < 1))
                //     return BadRequest(new { error = "กรุณากรอกคำถามและจำนวนตัวอักษรให้ถูกต้อง" });

                int eventId = await ActivityBuilder.__addActivityBuild(model, _configuration);

                if (eventId <= 0)
                {
                    await SafeLog(LOG_HEADER, "ADD_FAIL",
                        $"บันทึกกิจกรรมไม่สำเร็จ: {model.EVENT_NAME}", LOG_LINK, model.REC_BY);
                    return StatusCode(500, new { error = "บันทึกข้อมูลไม่สำเร็จ" });
                }

                await SafeLog(LOG_HEADER, "ADD",
                    $"เพิ่มกิจกรรม ID={eventId}, ชื่อ={model.EVENT_NAME}, กะ={model.Schedules.Count}, " +
                    $"คำถาม={model.Questions.Count}, คำมั่นสัญญา={(model.EVENT_ADDITIONAL ? "Y" : "N")}",
                    LOG_LINK, model.REC_BY);

                // ===== ส่งไป Firebase =====
                object cloud;
                try
                {
                    cloud = await new EventCloudBuilder(_httpFactory, _configuration).PushEventToCloud(eventId, model.REC_BY ?? "SYSADMIN");
                }
                catch (Exception exCloud)
                {
                    cloud = new { success = false, message = exCloud.Message };
                    await SafeLog(LOG_HEADER, "CLOUD_ERROR",
                        $"ส่ง Cloud ไม่สำเร็จ ID={eventId}: {exCloud.Message}", LOG_LINK, model.REC_BY ?? "SYSADMIN");
                }

                return Ok(new { success = true, eventId, cloud });
            }
            catch (Exception ex)
            {
                await SafeLog(LOG_HEADER, "ADD_ERROR",
                    $"Exception ตอนเพิ่มกิจกรรม ({model.EVENT_NAME}): {ex.Message}", LOG_LINK, model.REC_BY ?? "SYSADMIN");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // log พังต้องไม่ทำให้ request พัง
        private async Task SafeLog(string header, string action, string detail, string link, string? recBy)
        {
            try
            {
                if (detail.Length > 4000) detail = detail[..3997] + "...";
                await LogsBuilder.__postLogsBuilder(header, action, detail, link, recBy ?? "SYSTEM", _configuration);
            }
            catch { /* ignore */ }
        }

        [HttpGet("api/activity/qrcode/{id:int}")]
        public async Task<IActionResult> QrCode(int id, bool download = false)
        {
            try
            {
                var master = await MasterConfig.LoadAsync(_configuration);
                string baseUrl = master.Get("QR_EVENT_URL", "https://ytmt-gift.web.app/?event=")!;
                string url = baseUrl + id;

                using var gen  = new QRCodeGenerator();
                using var data = gen.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
                byte[] png = new PngByteQRCode(data).GetGraphic(20);

                return download
                    ? File(png, "image/png", $"QR_EVENT_{id}.png")
                    : File(png, "image/png");
            }
            catch (Exception ex)
            {
                await LogsBuilder.__postLogsBuilder("ActivityController.QrCode", "ERROR",
                    ex.Message, $"api/activity/qrcode/{id}", "SYSTEM", _configuration);
                return StatusCode(500, new { error = ex.Message });
            }
        }
    

        [HttpGet("api/activity/detail/{id:int}")]
        public async Task<IActionResult> GetActivityDetail(int id)
        {
            try
            {
                var data = await ActivityBuilder.__getActivityDetailBuild(id, _configuration);
                return data == null ? NotFound(new { error = "ไม่พบกิจกรรม" }) : Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("api/activity/updateactivity")]
        public async Task<IActionResult> UpdateActivity([FromForm] AddActivityModel model)
        {
            const string LOG_HEADER = "ACTIVITY";
            const string LOG_LINK   = "api/activity/updateactivity";
            try
            {
                if (model.ID is null or <= 0) return BadRequest(new { error = "ไม่พบรหัสกิจกรรม" });
                var err = ValidateActivity(model);
                if (err != null) return BadRequest(new { error = err });

                // ← เพิ่ม: เก็บข้อมูลเดิมไว้ก่อนแก้
                var before = await ActivityBuilder.__getActivityDetailBuild(model.ID.Value, _configuration);
                if (before == null) return NotFound(new { error = "ไม่พบกิจกรรม" });
                var changes = ActivityChangeLog.Build(before, model);

                int eventId = await ActivityBuilder.__updateActivityBuild(model, _configuration);
                if (eventId <= 0)
                {
                    await SafeLog(LOG_HEADER, "EDIT_FAIL", $"แก้ไขกิจกรรมไม่สำเร็จ ID={model.ID}", LOG_LINK, model.REC_BY);
                    return NotFound(new { error = "ไม่พบกิจกรรม หรือบันทึกไม่สำเร็จ" });
                }

                // ← เปลี่ยนข้อความ log
                await SafeLog(LOG_HEADER, "EDIT",
                    $"แก้ไขกิจกรรม ID={eventId} ({before.EventName}): {changes}",
                    LOG_LINK, model.REC_BY);

                object cloud;
                try { cloud = await new EventCloudBuilder(_httpFactory, _configuration).PushEventToCloud(eventId, model.REC_BY ?? "SYSADMIN"); }
                catch (Exception exCloud)
                {
                    cloud = new { success = false, errors = new[] { exCloud.Message } };
                    await SafeLog(LOG_HEADER, "CLOUD_ERROR", $"ส่ง Cloud ไม่สำเร็จ ID={eventId}: {exCloud.Message}", LOG_LINK, model.REC_BY ?? "SYSADMIN");
                }

                return Ok(new { success = true, eventId, cloud });
            }
            catch (Exception ex)
            {
                await SafeLog(LOG_HEADER, "EDIT_ERROR", $"Exception ตอนแก้ไขกิจกรรม ID={model.ID}: {ex.Message}", LOG_LINK, model.REC_BY ?? "SYSADMIN");
                return StatusCode(500, new { error = ex.Message });
            }
        }
    

        [HttpPost("api/activity/deleteactivity/{id:int}")]
        public async Task<IActionResult> DeleteActivity(int id, [FromForm] string? REC_BY)
        {
            const string LOG_HEADER = "ACTIVITY";
            const string LOG_LINK   = "api/activity/deleteactivity";
            try
            {
                var before = await ActivityBuilder.__getActivityDetailBuild(id, _configuration);
                if (before == null) return NotFound(new { error = "ไม่พบกิจกรรม หรือถูกลบไปแล้ว" });

                // 1) ลบบน Firebase ก่อน
                var (cloudOk, cloudMsg) = await new EventCloudBuilder(_httpFactory, _configuration).DeleteEventFromCloud(id);
                if (!cloudOk)
                {
                    await SafeLog(LOG_HEADER, "DELETE_CLOUD_FAIL",
                        $"ลบกิจกรรมบน Cloud ไม่สำเร็จ ID={id} ({before.EventName}): {cloudMsg}", LOG_LINK, REC_BY);
                    return StatusCode(502, new { error = "ลบข้อมูลบน Cloud ไม่สำเร็จ: " + cloudMsg });
                }

                // 2) soft delete ฝั่ง SQL
                bool ok = await ActivityBuilder.__deleteActivityBuild(id, REC_BY, _configuration);
                if (!ok)
                {
                    await SafeLog(LOG_HEADER, "DELETE_FAIL",
                        $"ลบบน Cloud แล้ว แต่ลบใน DB ไม่สำเร็จ ID={id} ({before.EventName})", LOG_LINK, REC_BY);
                    return StatusCode(500, new { error = "ลบบน Cloud แล้ว แต่บันทึกใน DB ไม่สำเร็จ" });
                }

                await SafeLog(LOG_HEADER, "DELETE",
                    $"ลบกิจกรรม ID={id} ({before.EventName}), Cloud {cloudMsg}", LOG_LINK, REC_BY);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                await SafeLog(LOG_HEADER, "DELETE_ERROR", $"Exception ตอนลบกิจกรรม ID={id}: {ex.Message}", LOG_LINK, REC_BY);
                return StatusCode(500, new { error = ex.Message });
            }
        }
    
    }
}