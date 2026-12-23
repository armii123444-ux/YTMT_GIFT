using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using YTMT_GIFT.Component;

namespace YTMT_GIFT.Controllers
{
    public class SsoController : Controller
    {
        private readonly IConfiguration _configuration;
        public SsoController(IConfiguration configuration) => _configuration = configuration;

        // GET /Sso/Member
        [HttpGet]
        public async Task<IActionResult> Member(int option)
        {
            // ⚠️ ดึง EMP_ID ของคนที่ login อยู่ ให้ใช้วิธีเดียวกับที่ใช้หา REC_BY ตอนบันทึกกิจกรรม
            var empId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? HttpContext.Session.GetString("HR_EMP_ID");

            if (string.IsNullOrWhiteSpace(empId))
                return RedirectToAction("Index", "Login");

            var secret = _configuration["Sso:Secret"];
            var url = _configuration["Sso:MemberUrl"];
            if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(url))
                return Problem("ยังไม่ได้ตั้งค่า Sso:Secret / Sso:MemberUrl");

            var token = SsoToken.Create(empId, secret);

            try
            {
                await LogsBuilder.__postLogsBuilder("SsoController.Member", "SSO_YOKO",
                    $"{empId} เข้าระบบจัดการผู้ใช้ (YOKO)", url, empId, _configuration);
            }
            catch { /* log ล้มเหลวไม่ต้องขวางการ redirect */ }

            return Redirect($"{url}?token={Uri.EscapeDataString(token)}&option={option}");
        }
    }
}