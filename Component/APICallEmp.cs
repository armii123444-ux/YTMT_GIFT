using System.Net;
using System.Net.Http.Json;
using YTMT_GIFT.Models;
using System.Collections.Concurrent;
using System.Text.Json;    

namespace YTMT_GIFT.Component
{
    public class EmployeeCloudBuilder
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _configuration;

        public EmployeeCloudBuilder(IHttpClientFactory httpFactory, IConfiguration configuration)
        {
            _httpFactory = httpFactory;
            _configuration = configuration;
        }

        public async Task<SyncEmployeeResult> PostEmployeeToCloud(List<CloudEmployeeModel> employees)
        {
            var result = new SyncEmployeeResult { Total = employees.Count };

            var master = await MasterConfig.LoadAsync(_configuration);
            string? apiUrl = master.Get("CLOUD_API_BASE_URL_EMPLOYEE");
            if (string.IsNullOrEmpty(apiUrl))
                throw new Exception("ไม่พบ CLOUD_API_BASE_URL_EMPLOYEE ใน GIFT_HR_EVENT_MASTER");

            int parallel = Math.Clamp(master.GetInt("SYNC_EMPLOYEE_PARALLEL", 5), 1, 20);

            var client = _httpFactory.CreateClient("CloudApi");
            var errors = new ConcurrentBag<string>();
            int created = 0, updated = 0, failed = 0;

            await Parallel.ForEachAsync(employees,
                new ParallelOptions { MaxDegreeOfParallelism = parallel },
                async (emp, ct) =>
                {
                    emp.EmployeeId = emp.EmployeeId?.Trim();
                    emp.Name       = emp.Name?.Trim();
                    emp.Shift      = emp.Shift?.Trim();
                    emp.Plant      = emp.Plant?.Trim();
                    emp.Dept       = emp.Dept?.Trim();
                    emp.Status     = emp.Status?.Trim();

                    if (string.IsNullOrEmpty(emp.EmployeeId))
                    {
                        Interlocked.Increment(ref failed);
                        errors.Add("พบพนักงานที่ไม่มี employeeId");
                        return;
                    }

                    try
                    {
                        var (status, body) = await SendOne(client, emp, apiUrl);

                        if (status == HttpStatusCode.Conflict)   // 409 → ลองใหม่ 1 ครั้ง
                        {
                            await Task.Delay(500, ct);
                            (status, body) = await SendOne(client, emp, apiUrl);
                        }

                        switch (status)
                        {
                            case HttpStatusCode.Created:   Interlocked.Increment(ref created); break;
                            case HttpStatusCode.NoContent: Interlocked.Increment(ref updated); break;
                            default:
                                Interlocked.Increment(ref failed);
                                string? shortBody = body?.Length > 200 ? body.Substring(0, 200) : body;
                                errors.Add($"{emp.EmployeeId}: HTTP {(int)status} {shortBody}");
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        Interlocked.Increment(ref failed);
                        errors.Add($"{emp.EmployeeId}: {ex.Message}");
                    }
                });

            result.Created = created;
            result.Updated = updated;
            result.Failed  = failed;
            result.Errors  = errors.ToList();

            // log สรุปครั้งเดียว (ใส่รายการที่ล้มเหลวสูงสุด 100 รายการ)
            await LogsBuilder.__postLogsBuilder("EmployeeCloudBuilder.PostEmployeeToCloud", "POST",
                $"ทั้งหมด {result.Total} | สร้างใหม่ {created} | อัปเดต {updated} | ล้มเหลว {failed}"
                + (failed > 0 ? Environment.NewLine + string.Join(Environment.NewLine, result.Errors.Take(100)) : ""),
                apiUrl, "SYSTEM", _configuration);

            return result;
        }

        private static async Task<(HttpStatusCode Status, string Body)> SendOne(HttpClient client, CloudEmployeeModel emp, string apiUrl)
        {
            using var res = await client.PostAsJsonAsync(apiUrl, emp);
            string body = res.IsSuccessStatusCode ? "" : await res.Content.ReadAsStringAsync();
            return (res.StatusCode, body);
        }
    
        // ดึงรหัสพนักงานทั้งหมดจาก Firebase (ผ่าน API cloud)
        private static async Task<List<string>> FetchCloudEmployeeIds(HttpClient client, string apiUrl)
        {
            using var res = await client.GetAsync(apiUrl);
            string body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
                throw new Exception($"GET {apiUrl} ล้มเหลว HTTP {(int)res.StatusCode}: {body}");

            using var doc = JsonDocument.Parse(body);
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            CollectIds(doc.RootElement, ids, depth: 0);

            return ids.ToList();
        }

        private static void CollectIds(JsonElement el, HashSet<string> ids, int depth)
        {
            if (depth > 3) return;

            if (el.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in el.EnumerateArray())
                    CollectIds(item, ids, depth + 1);
                return;
            }

            if (el.ValueKind != JsonValueKind.Object) return;

            // object ที่มี employeeId อยู่ข้างใน
            foreach (var prop in el.EnumerateObject())
            {
                if (prop.Name.Equals("employeeId", StringComparison.OrdinalIgnoreCase)
                    && prop.Value.ValueKind == JsonValueKind.String)
                {
                    string? id = prop.Value.GetString()?.Trim();
                    if (!string.IsNullOrEmpty(id)) ids.Add(id);
                    return;
                }
            }

            // object ห่อ (data/items/...) หรือ object ที่ใช้รหัสเป็น key
            foreach (var prop in el.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Array)
                    CollectIds(prop.Value, ids, depth + 1);
                else if (prop.Value.ValueKind == JsonValueKind.Object)
                {
                    int before = ids.Count;
                    CollectIds(prop.Value, ids, depth + 1);
                    // ข้างในไม่มี employeeId → ใช้ชื่อ key เป็นรหัส
                    if (ids.Count == before && !string.IsNullOrWhiteSpace(prop.Name))
                        ids.Add(prop.Name.Trim());
                }
            }
        }

        private static async Task<HttpStatusCode> DeleteOne(HttpClient client, string apiUrl, string employeeId)
        {
            string url = apiUrl.TrimEnd('/') + "/" + Uri.EscapeDataString(employeeId);
            using var res = await client.DeleteAsync(url);
            return res.StatusCode;
        }

        // ลบรหัสที่มีใน Firebase แต่ไม่มีใน SQL
        public async Task DeleteMissingFromCloud(List<CloudEmployeeModel> sqlEmployees, SyncEmployeeResult result)
        {
            var master = await MasterConfig.LoadAsync(_configuration);
            string? apiUrl = master.Get("CLOUD_API_BASE_URL_EMPLOYEE");
            if (string.IsNullOrEmpty(apiUrl))
                throw new Exception("ไม่พบ CLOUD_API_BASE_URL_EMPLOYEE ใน GIFT_HR_EVENT_MASTER");

            if (!master.GetBool("SYNC_EMPLOYEE_DELETE_ENABLED", false))
            {
                result.DeleteSkippedReason = "ปิดการลบไว้ (SYNC_EMPLOYEE_DELETE_ENABLED)";
                return;
            }

            // ตัวกันที่ 1: SQL ไม่มีข้อมูล → ห้ามลบ
            if (sqlEmployees.Count == 0)
            {
                result.DeleteSkippedReason = "SQL ไม่มีข้อมูลพนักงาน ยกเลิกการลบ";
                return;
            }

            int parallel   = Math.Clamp(master.GetInt("SYNC_EMPLOYEE_PARALLEL", 5), 1, 20);
            int maxPercent = Math.Clamp(master.GetInt("SYNC_EMPLOYEE_MAX_DELETE_PERCENT", 10), 0, 100);

            var client = _httpFactory.CreateClient("CloudApi");

            // ตั้งต้นจาก Firebase
            List<string> cloudIds = await FetchCloudEmployeeIds(client, apiUrl);
            result.CloudTotal = cloudIds.Count;

            var sqlIds = new HashSet<string>(
                sqlEmployees.Where(e => !string.IsNullOrWhiteSpace(e.EmployeeId))
                            .Select(e => e.EmployeeId!.Trim()),
                StringComparer.OrdinalIgnoreCase);

            List<string> toDelete = cloudIds.Where(id => !sqlIds.Contains(id)).ToList();
            if (toDelete.Count == 0) return;

            // ตัวกันที่ 2: ต้องลบเยอะผิดปกติ → ข้าม
            double percent = cloudIds.Count == 0 ? 0 : toDelete.Count * 100.0 / cloudIds.Count;
            if (percent > maxPercent)
            {
                result.DeleteSkippedReason =
                    $"ต้องลบ {toDelete.Count}/{cloudIds.Count} ({percent:0.#}%) เกินกำหนด {maxPercent}% กรุณาตรวจสอบ";
                return;
            }

            var errors = new ConcurrentBag<string>();
            var deletedIds = new ConcurrentBag<string>();
            int deleteFailed = 0;

            await Parallel.ForEachAsync(toDelete,
                new ParallelOptions { MaxDegreeOfParallelism = parallel },
                async (id, ct) =>
                {
                    try
                    {
                        var status = await DeleteOne(client, apiUrl, id);
                        if (status is HttpStatusCode.OK or HttpStatusCode.NoContent or HttpStatusCode.NotFound)
                            deletedIds.Add(id);
                        else
                        {
                            Interlocked.Increment(ref deleteFailed);
                            errors.Add($"DELETE {id}: HTTP {(int)status}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Interlocked.Increment(ref deleteFailed);
                        errors.Add($"DELETE {id}: {ex.Message}");
                    }
                });

            result.Deleted = deletedIds.Count;
            result.DeleteFailed = deleteFailed;
            result.Errors.AddRange(errors);

            await LogsBuilder.__postLogsBuilder("EmployeeCloudBuilder.DeleteMissingFromCloud", "DELETE",
                $"Cloud {cloudIds.Count} | SQL {sqlIds.Count} | ลบ {result.Deleted} | ล้มเหลว {deleteFailed}"
                + Environment.NewLine + "รหัสที่ลบ: " + string.Join(", ", deletedIds.Take(200)),
                apiUrl, "SYSTEM", _configuration);
        }

        // ทำครบชุด: เพิ่ม/อัปเดต → ลบส่วนเกิน
        public async Task<SyncEmployeeResult> SyncEmployeeFull(List<CloudEmployeeModel> employees)
        {
            var result = await PostEmployeeToCloud(employees);

            // ถ้าส่งไม่สำเร็จเกินครึ่ง แปลว่า cloud น่าจะมีปัญหา → ไม่ลบ
            if (result.Total > 0 && result.Failed * 2 > result.Total)
            {
                result.DeleteSkippedReason = "ส่งข้อมูลล้มเหลวเกินครึ่ง ข้ามการลบ";
                return result;
            }

            await DeleteMissingFromCloud(employees, result);

            if (!string.IsNullOrEmpty(result.DeleteSkippedReason))
                await LogsBuilder.__postLogsBuilder("EmployeeCloudBuilder.SyncEmployeeFull", "WARNING",
                    result.DeleteSkippedReason, null, "SYSTEM", _configuration);

            return result;
        }
    
    }

    public static class SyncEmployeeJob
    {
        private static int _running = 0;

        public static bool IsRunning => _running == 1;
        public static DateTime? StartedAt { get; private set; }
        public static DateTime? FinishedAt { get; private set; }
        public static SyncEmployeeResult? LastResult { get; private set; }
        public static string? LastError { get; private set; }

        // คืน false ถ้ามีงานกำลังรันอยู่
        public static bool TryStart(Func<Task<SyncEmployeeResult>> work, IConfiguration configuration)
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) == 1) return false;

            StartedAt = DateTime.Now;
            FinishedAt = null;
            LastError = null;

            _ = Task.Run(async () =>
            {
                try
                {
                    LastResult = await work();
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    await LogsBuilder.__postLogsBuilder("SyncEmployeeJob", "ERROR",
                        ex.Message + Environment.NewLine + ex.StackTrace, null, "SYSTEM", configuration);
                }
                finally
                {
                    FinishedAt = DateTime.Now;
                    Interlocked.Exchange(ref _running, 0);
                }
            });

            return true;
        }
    }


}
