
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using YTMT_GIFT.Component;
using YTMT_GIFT.Models;
using System.DirectoryServices;

namespace YTMT_GIFT.Controllers
{
    public class LoginController : Controller
    {
        
         private readonly ILogger<LoginController> _logger;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpFactory;
        private readonly Member Mem;
        private readonly ProductModel pm;

        public LoginController(ILogger<LoginController> logger, IConfiguration configuration, ProductModel context, IHttpClientFactory httpFactory)
        {
            _logger = logger;
            _configuration = configuration;
            Mem = new Member(_configuration);
            pm = context;
            _httpFactory = httpFactory;
        }

        public IActionResult Login()
        {
            return View();
        }

        [HttpGet("api/login/authenAD")]
        public async Task<IActionResult> AuthenAD(string username, string password)
        {
            try
            {
                // Check Authentication in sql values first (if needed)
                var CheckAuth = await LoginBuilder.GetSqlAuthBuild(username, _configuration);
                if (CheckAuth == null || CheckAuth.Count == 0)
                {
                    return StatusCode(401, new { error = "ไม่พบผู้ใช้ในระบบ กรุณาติดต่อ Admin เพื่อขอสิทธิ์เข้าถึง" });
                }else
                {
                    // SQL authentication passed, proceed with AD authentication
                    // Call your AD authentication logic here
                    var result = await  LoginBuilder.GetADLoginBuild(username, password,CheckAuth[0].ROLES, HttpContext, Mem, pm);
                    return StatusCode(200, result);
                }

                
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("api/login/logout")] // หรือ [HttpGet("api/login/logout")] ให้ตรงกับที่หน้าเว็บเรียก
        public async Task<IActionResult> Logout()
        {
            var cookieNames = new[]
            {
                "PRO_DEPT",
                "PRO_DEPT_NAME",
                "PRO_GROUP",
                "PRO_MAIL",
                "PRO_NAME",
                "PRO_PASS",
                "PRO_PHONE",
                "PRO_PLANT",
                "PRO_PLANT_NAME",
                "PRO_USER_ID",
                "PRO_USERNAME",
                "PRO_ROLES",
                ".AspNetCore.Session"
            };

            foreach (var name in cookieNames)
            {
                Response.Cookies.Delete(name, new CookieOptions
                {
                    Path = "/"
                });
            }

            HttpContext.Session.Clear();
            return Ok(new { message = "Logged out" });
        }


        [HttpPost("api/staff/synccloud")]
        public async Task<IActionResult> SyncStaffCloud(string recBy)
        {
            string recBy1 = recBy ?? "SYSADMIN";   // ใช้วิธีดึงชื่อผู้ใช้แบบเดียวกับหน้าอื่น
            string link = "/api/staff/synccloud";

            try
            {
                var master = await MasterConfig.LoadAsync(_configuration);
                link = master.Get("CLOUD_API_BASE_URL_STAFF") ?? link;

                SyncStaffResult result = await LoginBuilder.SyncStaffToCloudBuilder(_configuration, _httpFactory);

                string detail = $"ทั้งหมด {result.Total} | เพิ่ม {result.Created} | อัปเดต {result.Updated} | ลบ {result.Deleted} | ล้มเหลว {result.Failed}";
                if (result.Failed > 0)
                    detail += " | " + string.Join(" ; ", result.Errors.Take(5));

                await LogsBuilder.__postLogsBuilder(
                    result.Failed > 0 ? "SYNC_STAFF_WARNING" : "SYNC_STAFF",  // header
                    "POST",  // action
                    detail,                                               // detail
                    link,                                               // link
                    recBy1,
                    _configuration);

                return Ok(result);
            }
            catch (Exception ex)
            {
                await LogsBuilder.__postLogsBuilder(
                    "SYNC_STAFF_ERROR", "ERROR", ex.Message,
                    link, recBy1, _configuration);

                return StatusCode(500, new { message = ex.Message });
            }
        }


    }
}