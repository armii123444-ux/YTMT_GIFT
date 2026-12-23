using System.Data;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using YTMT_GIFT.Models;

namespace YTMT_GIFT.Component
{
    public class EventCloudBuilder
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _configuration;

        public EventCloudBuilder(IHttpClientFactory httpFactory, IConfiguration configuration)
        {
            _httpFactory = httpFactory;
            _configuration = configuration;
        }

        // อ่านกิจกรรมจาก DB แล้วส่งไป Firebase: ชุดที่ 1 events, ชุดที่ 2 schedule
        public async Task<PushEventResult> PushEventToCloud(int eventId, string recBy)
        {
            var result = new PushEventResult { EventId = eventId };
            var sqlHelper = new Connection(_configuration);


            var master = await MasterConfig.LoadAsync(_configuration);
            string? eventUrl    = master.Get("CLOUD_API_BASE_URL_EVENT");
            string? scheduleUrl = master.Get("CLOUD_API_BASE_URL_SCHEDULE");
            if (string.IsNullOrEmpty(eventUrl) || string.IsNullOrEmpty(scheduleUrl))
                throw new Exception("ไม่พบ CLOUD_API_BASE_URL_EVENT / CLOUD_API_BASE_URL_SCHEDULE ใน GIFT_HR_EVENT_MASTER");

            var param = new Dictionary<string, object?> { ["@p1"] = eventId };

            DataTable main = await sqlHelper.QuerySql(ActivityStrSQL.strSqlFetchEventMain(), param, _configuration);
            if (main.Rows.Count == 0)
                throw new Exception($"ไม่พบกิจกรรม ID {eventId}");

            DataTable questions = await sqlHelper.QuerySql(ActivityStrSQL.strSqlFetchEventQuestion(), param, _configuration);
            DataTable schedules = await sqlHelper.QuerySql(ActivityStrSQL.strSqlFetchEventSchedule(), param, _configuration);

            var client = _httpFactory.CreateClient("CloudApi");

            // ===== ชุดที่ 1: events =====
            var eventBody = new Dictionary<string, object?>
            {
                ["Event_ID"]   = eventId.ToString(),
                ["Event_Name"] = main.Rows[0]["EVENT_NAME"]?.ToString()
            };

            int n = 1;
            foreach (DataRow q in questions.Rows)
            {
                eventBody[$"Q{n}_ID"]        = q["ID"].ToString();
                eventBody[$"Q{n}_Name"]      = q["QUESTION"]?.ToString();
                eventBody[$"Q{n}_MaxLength"] = q["SIZE_DIGITS"] == DBNull.Value ? null : Convert.ToInt32(q["SIZE_DIGITS"]);
                eventBody[$"Q{n}_Required"]  = q["SEQ_QUESTION"] != DBNull.Value && Convert.ToBoolean(q["SEQ_QUESTION"]);
                n++;
            }

            var (eventStatus, eventResBody) = await PostWithRetry(client, eventUrl, eventBody);
            result.EventStatus = (int)eventStatus;

            if (!IsSuccess(eventStatus))
            {
                result.Errors.Add($"events: HTTP {(int)eventStatus} {Short(eventResBody)}");
                await WriteLog(result, eventUrl, recBy);
                return result;   // ถ้า event ส่งไม่ได้ ไม่ต้องส่ง schedule
            }

            // ===== ชุดที่ 2: schedule (ทีละแถว) =====
            result.ScheduleTotal = schedules.Rows.Count;
            foreach (DataRow s in schedules.Rows)
            {

                if (string.IsNullOrEmpty(s["START_TIME"]?.ToString()) || string.IsNullOrEmpty(s["END_TIME"]?.ToString()))
                {
                    result.Errors.Add($"schedule {s["SHIFT_WORK"]?.ToString()?.Trim()} {s["SCHEDULE_DATE"]?.ToString()}: ไม่มีเวลาเริ่ม/สิ้นสุดใน DB");
                    continue;
                }

                var body = new CloudScheduleModel
                {
                    EventId   = eventId.ToString(),
                    Shift     = s["SHIFT_NAME"]?.ToString()?.Trim(),
                    Date      = s["SCHEDULE_DATE"] == DBNull.Value ? null
                                : Convert.ToDateTime(s["SCHEDULE_DATE"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    StartTime = FormatTime(s["START_TIME"]),
                    EndTime   = FormatTime(s["END_TIME"])
                };

                var (status, resBody) = await PostWithRetry(client, scheduleUrl, body);
                if (IsSuccess(status)) result.ScheduleSuccess++;
                else result.Errors.Add($"schedule {body.Shift} {body.Date}: HTTP {(int)status} {Short(resBody)}");
            }

            result.Success = result.ScheduleSuccess == result.ScheduleTotal;
            await WriteLog(result, eventUrl + " | " + scheduleUrl, recBy);
            return result;
        }

        private static async Task<(HttpStatusCode Status, string Body)> PostWithRetry<T>(HttpClient client, string url, T body)
        {
            var res = await SendOne(client, url, body);
            if (res.Status == HttpStatusCode.Conflict)   // 409 → ลองใหม่ 1 ครั้ง
            {
                await Task.Delay(500);
                res = await SendOne(client, url, body);
            }
            return res;
        }

        private static async Task<(HttpStatusCode Status, string Body)> SendOne<T>(HttpClient client, string url, T body)
        {
            using var res = await client.PostAsJsonAsync(url, body);
            return (res.StatusCode, await res.Content.ReadAsStringAsync());
        }

        private static bool IsSuccess(HttpStatusCode s)
            => s is HttpStatusCode.OK or HttpStatusCode.Created or HttpStatusCode.NoContent;

        private static string? FormatTime(object v) => v switch
        {
            TimeSpan t => t.ToString(@"hh\:mm"),
            DateTime d => d.ToString("HH:mm"),
            _          => null
        };

        private static string Short(string? s) => s is { Length: > 200 } ? s[..200] : s ?? "";

        private async Task WriteLog(PushEventResult r, string link, string recBy)
        {
            string detail = $"EVENT_ID {r.EventId} | events HTTP {r.EventStatus} | schedule {r.ScheduleSuccess}/{r.ScheduleTotal}"
                + (r.Errors.Count > 0 ? Environment.NewLine + string.Join(Environment.NewLine, r.Errors) : "");
            await LogsBuilder.__postLogsBuilder("EventCloudBuilder.PushEventToCloud", r.Success ? "POST" : "ERROR",
                detail, link, recBy, _configuration);
        }
    
        public async Task<(bool Success, string Message)> DeleteEventFromCloud(int eventId)
        {
            var master = await MasterConfig.LoadAsync(_configuration);
            string? eventUrl    = master.Get("CLOUD_API_BASE_URL_EVENT");      // .../YTMTGift/events
            string? scheduleUrl = master.Get("CLOUD_API_BASE_URL_SCHEDULE");   // .../YTMTGift/schedule
            if (string.IsNullOrWhiteSpace(eventUrl) || string.IsNullOrWhiteSpace(scheduleUrl))
                return (false, "ไม่พบ CLOUD_API_BASE_URL_EVENT / CLOUD_API_BASE_URL_SCHEDULE ใน GIFT_HR_EVENT_MASTER");

            var client = _httpFactory.CreateClient("CloudApi");
            var sqlHelper = new Connection(_configuration);
            var param = new Dictionary<string, object?> { ["@p1"] = eventId };
            var errors = new List<string>();
            var id = Uri.EscapeDataString(eventId.ToString());

            // ===== 1) ลบ schedule ทีละกะ =====
            DataTable schedules = await sqlHelper.QuerySql(ActivityStrSQL.strSqlFetchEventSchedule(), param, _configuration);

            var shifts = schedules.Rows.Cast<DataRow>()
                .Select(r => r["SHIFT_NAME"]?.ToString()?.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct()
                .ToList();

            int schOk = 0;
            foreach (var shift in shifts)
            {
                var url = $"{scheduleUrl.TrimEnd('/')}/{id}/{Uri.EscapeDataString(shift!)}";
                var (status, body) = await DeleteOne(client, url);
                if (IsDeleted(status)) schOk++;
                else errors.Add($"schedule {shift}: HTTP {(int)status} {Short(body)}");
            }

            // schedule ลบไม่ครบ → ยังไม่ลบ event (กดลบซ้ำได้ กะที่ลบแล้วจะได้ 404 = ผ่าน)
            if (errors.Count > 0)
                return (false, $"schedule {schOk}/{shifts.Count} | " + string.Join(" | ", errors));

            // ===== 2) ลบ event =====
            var (evStatus, evBody) = await DeleteOne(client, $"{eventUrl.TrimEnd('/')}/{id}");
            if (!IsDeleted(evStatus))
                return (false, $"schedule {schOk}/{shifts.Count} | events HTTP {(int)evStatus} {Short(evBody)}");

            return (true, $"schedule {schOk}/{shifts.Count} | events HTTP {(int)evStatus}");
        }

        private static async Task<(HttpStatusCode Status, string Body)> DeleteOne(HttpClient client, string url)
        {
            using var res = await client.DeleteAsync(url);
            return (res.StatusCode, await res.Content.ReadAsStringAsync());
        }

        // 404 = ไม่มีบน Cloud อยู่แล้ว → ถือว่าลบสำเร็จ
        private static bool IsDeleted(HttpStatusCode s)
            => s is HttpStatusCode.OK or HttpStatusCode.NoContent or HttpStatusCode.NotFound;

    }
}