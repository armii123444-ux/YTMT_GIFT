using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using System.Collections.Concurrent;
using YTMT_GIFT.Models;
using YTMT_GIFT.Component;

namespace Controllers
{
    [ApiController]
    public class APICallEmployeeListController : ControllerBase
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _configuration;

        public APICallEmployeeListController(IHttpClientFactory httpFactory, IConfiguration configuration)
        {
            _httpFactory = httpFactory;
            _configuration = configuration;
        }

        [HttpGet("api/emp/synccloud")]
        [HttpPost("api/emp/synccloud")]
        public async Task<IActionResult> SyncEmployeeToCloud()
        {
            try
            {
                List<EmployeeModel> empList = await EmployeeBuilder.fetchEmpBuilder(0, _configuration);

                List<CloudEmployeeModel> employees = empList.Select(e => new CloudEmployeeModel
                {
                    EmployeeId = e.EMP_ID,
                    Name       = e.EMP_NAME,
                    Shift      = e.SHIFT_NAME,
                    Plant      = e.PLANT_NAME,
                    Dept       = e.DEPT_NAME,
                    Status     = e.RESIGN == true ? "resigned" : "active"
                }).ToList();

                var builder = new EmployeeCloudBuilder(_httpFactory, _configuration);

                bool started = SyncEmployeeJob.TryStart(() => builder.SyncEmployeeFull(employees), _configuration);

                if (!started)
                    return Conflict(new { message = "กำลัง sync อยู่ กรุณารอให้เสร็จก่อน", startedAt = SyncEmployeeJob.StartedAt });

                return Accepted(new { message = "เริ่ม sync แล้ว", total = employees.Count, startedAt = SyncEmployeeJob.StartedAt });
            }
            catch (Exception ex)
            {
                await LogsBuilder.__postLogsBuilder("APICallEmployeeListController.SyncEmployeeToCloud", "ERROR",
                    ex.Message + Environment.NewLine + ex.StackTrace, "api/emp/synccloud", "SYSTEM", _configuration);
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("api/emp/synccloud/status")]
        public IActionResult SyncStatus()
        {
            return Ok(new
            {
                running    = SyncEmployeeJob.IsRunning,
                startedAt  = SyncEmployeeJob.StartedAt,
                finishedAt = SyncEmployeeJob.FinishedAt,
                result     = SyncEmployeeJob.LastResult,
                error      = SyncEmployeeJob.LastError
            });
        }
    
    }
}