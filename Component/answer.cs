using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using YTMT_GIFT.Models;
using System.Xml.Linq;
using System.Globalization;

namespace YTMT_GIFT.Component
{
    public class AnswerBuilder
    {
        public static Task<SyncCloudResult> SyncAllFromCloudBuilder(string recBy, IHttpClientFactory httpFactory, IConfiguration configuration) => new AnswerData().SyncAllFromCloud(recBy, httpFactory, configuration);
        public static Task<List<AnswerEventModel>> fetchAnswerEventsBuilder(IConfiguration configuration) => AnswerData.fetchAnswerEventsBuilder(configuration);
        public static Task<AnswerDetailModel> fetchAnswerDetailBuilder(int eventId, IConfiguration configuration) => AnswerData.fetchAnswerDetailBuilder(eventId, configuration);
    }

    public class AnswerData
    {

        private static readonly TimeSpan TH = TimeSpan.FromHours(7);

        public static async Task<List<AnswerEventModel>> fetchAnswerEventsBuilder(IConfiguration configuration)
        {
            var sqlHelper = new Connection(configuration);
            var model = new AnswerDetailModel();
            DataTable dt = await sqlHelper.QueryTable(AnswerStrSQL.strSqlFetchAnswerEvents(), new List<SqlParameter>());

            return dt.AsEnumerable().Select(r => new AnswerEventModel
            {
                Id            = r.Field<int>("ID"),
                Name          = r.Field<string?>("EVENT_NAME"),
                RecDate       = r.Field<DateTime?>("REC_DATE"),
                QuestionCount = r.Field<int>("QUESTION_COUNT"),
                Registered    = r.Field<int>("REGISTERED"),
                Received      = r.Field<int>("RECEIVED")
            }).ToList();

        }

        public static async Task<AnswerDetailModel> fetchAnswerDetailBuilder(int eventId, IConfiguration configuration)
        {
            var sqlHelper = new Connection(configuration);
            List<SqlParameter> P() => new() { new("@p1", SqlDbType.Int) { Value = eventId } };

            DataTable dtQ = await sqlHelper.QueryTable(AnswerStrSQL.strSqlFetchAnswerQuestions(), P());
            DataTable dtE = await sqlHelper.QueryTable(AnswerStrSQL.strSqlFetchAnswerEmployees(), P());
            DataTable dtA = await sqlHelper.QueryTable(AnswerStrSQL.strSqlFetchAnswerValues(), P());
            DataTable dtSch = await sqlHelper.QueryTable(AnswerStrSQL.strSqlFetchAnswerSchedules(), 
                            new List<SqlParameter> { new("@p1", SqlDbType.Int) { Value = eventId } });

            // จัดกลุ่มคำตอบตามรหัสพนักงาน -> { QUESTION_ID: ANSWER }
            var answerMap = dtA.AsEnumerable()
                .Where(r => r["EMP_ID"] != DBNull.Value && r["QUESTION_ID"] != DBNull.Value)
                .GroupBy(r => r.Field<string>("EMP_ID")!.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(r => r.Field<int>("QUESTION_ID"))
                        .ToDictionary(x => x.Key, x => x.First().Field<string?>("ANSWER")),
                    StringComparer.OrdinalIgnoreCase);

            return new AnswerDetailModel
            {
                Questions = dtQ.AsEnumerable().Select(r => new AnswerQuestionModel
                {
                    Id   = r.Field<int>("ID"),
                    No   = Convert.ToInt32(r["QUESTION_NO"]),
                    Text = r.Field<string?>("QUESTION")
                }).ToList(),

                Schedules = dtSch.AsEnumerable().Select(r => new AnswerScheduleModel
                {
                    Shift     = r["SHIFT"]?.ToString(),
                    Date      = r["SCHEDULE_DATE"]?.ToString(),
                    StartTime = r["START_TIME"] == DBNull.Value ? null : r["START_TIME"].ToString(),
                    EndTime   = r["END_TIME"] == DBNull.Value ? null : r["END_TIME"].ToString()
                }).ToList(),

                Rows = dtE.AsEnumerable().Select(r =>
                {
                    var empId = (r.Field<string?>("EMPID") ?? "").Trim();
                    return new AnswerEmpRowModel
                    {
                        EmpId    = empId,
                        EmpName  = r.Field<string?>("EMP_NAME"),
                        ShiftNew = r.Field<string?>("SHIFT_NEW"),
                        Status   = Convert.ToInt32(r["STATUS_GIFT"]),
                        Answers  = answerMap.TryGetValue(empId, out var a) ? a : new()
                    };
                }).ToList()
            };
        }

        public async Task<SyncCloudResult> SyncAllFromCloud(string recBy, IHttpClientFactory httpFactory, IConfiguration configuration)
        {
            var result = new SyncCloudResult();

            result.Register = await SyncRegisterFromCloud(recBy, httpFactory, configuration);
            if (!result.Register.Success)
            {
                result.Message = "ดึงข้อมูลลงทะเบียนไม่สำเร็จ: " + result.Register.Message;
                return result;
            }

            result.Answer = await SyncAnswerFromCloud(recBy, configuration, httpFactory);
            result.Success = result.Answer.Success;
            result.Message = result.Success
                ? "ดึงข้อมูลลงทะเบียนและคำตอบเรียบร้อย"
                : "ดึงคำตอบไม่สำเร็จ: " + result.Answer.Message;
            return result;
        }

        // ===== 1) ลงทะเบียน → GIFT_HR_EVENT_DETAIL =====
        public async Task<SyncRegisterResult> SyncRegisterFromCloud(string recBy, IHttpClientFactory httpFactory, IConfiguration configuration)
        {
            var result = new SyncRegisterResult();
            string? url = null;

            try
            {
                var master = await MasterConfig.LoadAsync(configuration);
                url = master.Get("CLOUD_API_BASE_URL_REGISTER");
                if (string.IsNullOrWhiteSpace(url))
                    throw new InvalidOperationException("ไม่พบค่า CLOUD_API_BASE_URL_REGISTER ในตาราง Master");

                var json = await httpFactory.CreateClient("CloudApi").GetStringAsync(url);
                var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, CloudRegisterModel?>?>>(json)
                           ?? new();

                var rows = data
                    .Where(e => int.TryParse(e.Key, out _) && e.Value != null)
                    .SelectMany(e => e.Value!
                        .Where(p => p.Value != null && !string.IsNullOrWhiteSpace(p.Key))
                        .Select(p => new RegisterRowModel
                        {
                            EventId = int.Parse(e.Key),
                            EmpId = p.Key.Trim(),
                            ShiftNew = p.Value!.ShiftNew?.Trim().ToUpperInvariant(),
                            Status = p.Value.Status,
                            UpdatedAt = ToThaiTime(p.Value.UpdatedAt)
                        }))
                    .ToList();

                result.Total = rows.Count;
                if (rows.Count > 0)
                    (result.Inserted, result.Updated) = await MergeAsync(AnswerStrSQL.strSqlMergeEventDetail(), rows, recBy, configuration);

                result.Success = true;
                result.Message = $"ลงทะเบียน: ทั้งหมด {result.Total}, เพิ่มใหม่ {result.Inserted}, อัปเดต {result.Updated}";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
            }

            await WriteLog("SyncRegisterFromCloud", "SYNC_REGISTER", result, url, recBy, configuration);
            return result;
        }

        // ===== 2) คำตอบ → GIFT_HR_EVENT_ANSWER =====
        public async Task<SyncRegisterResult> SyncAnswerFromCloud(string recBy, IConfiguration configuration, IHttpClientFactory httpFactory)
        {
            var result = new SyncRegisterResult();
            string? url = null;

            try
            {
                var master = await MasterConfig.LoadAsync(configuration);
                url = master.Get("CLOUD_API_BASE_URL_REPORT_EVENT");
                if (string.IsNullOrWhiteSpace(url))
                    throw new InvalidOperationException("ไม่พบค่า CLOUD_API_BASE_URL_REPORT_EVENT ในตาราง Master");

                var json = await httpFactory.CreateClient("CloudApi").GetStringAsync(url);
                // { eventId: { empId: { "Q1": {answer,id}, "Q2": {...}, "updatedAt": 123 } } }
                var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, JsonElement>?>>(json)
                           ?? new();

                var rows = new List<AnswerRowModel>();
                foreach (var (evKey, emps) in data)
                {
                    if (!int.TryParse(evKey, out var eventId) || emps == null) continue;

                    foreach (var (empKey, emp) in emps)
                    {
                        if (emp.ValueKind != JsonValueKind.Object || string.IsNullOrWhiteSpace(empKey)) continue;

                        DateTime? at = emp.TryGetProperty("updatedAt", out var u) && u.TryGetInt64(out var ms)
                            ? ToThaiTime(ms) : null;

                        foreach (var p in emp.EnumerateObject())
                        {
                            // เอาเฉพาะ key รูปแบบ Q1, Q2, ... ที่เป็น object
                            if (p.Value.ValueKind != JsonValueKind.Object) continue;
                            if (p.Name.Length < 2 || char.ToUpperInvariant(p.Name[0]) != 'Q'
                                || !int.TryParse(p.Name[1..], out var qNo)) continue;

                            rows.Add(new AnswerRowModel
                            {
                                EventId = eventId,
                                EmpId = empKey.Trim(),
                                QuestionNo = qNo,
                                Answer = p.Value.TryGetProperty("answer", out var a) && a.ValueKind == JsonValueKind.String
                                    ? a.GetString()?.Trim() : null,
                                UpdatedAt = at
                            });
                        }
                    }
                }

                result.Total = rows.Count;
                if (rows.Count > 0)
                    (result.Inserted, result.Updated) = await MergeAsync(AnswerStrSQL.strSqlMergeEventAnswer(), rows, recBy, configuration);

                result.Success = true;
                result.Message = $"คำตอบ: ทั้งหมด {result.Total}, เพิ่มใหม่ {result.Inserted}, อัปเดต {result.Updated}";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
            }

            await WriteLog("SyncAnswerFromCloud", "SYNC_ANSWER", result, url, recBy, configuration);
            return result;
        }
        

        // ===== Helpers =====
        private static DateTime? ToThaiTime(long ms) =>
            ms > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TH).DateTime : null;

        private async Task<(int inserted, int updated)> MergeAsync<T>(string sql, List<T> rows, string recBy, IConfiguration configuration)
        {
            var param = new List<SqlParameter>
            {
                new("@p1", SqlDbType.NVarChar, -1) { Value = ToXml(rows) },
                new("@p2", SqlDbType.NVarChar, 150) { Value = recBy }
            };

            var sqlHelper = new Connection(configuration);
            DataTable dt = await sqlHelper.QueryTable(sql, param);

            return dt.Rows.Count > 0
                ? (Convert.ToInt32(dt.Rows[0]["INSERTED"]), Convert.ToInt32(dt.Rows[0]["UPDATED"]))
                : (0, 0);
        }

        private async Task WriteLog(string method, string action, SyncRegisterResult r, string? url, string recBy, IConfiguration configuration)
        {
            try
            {
                await LogsBuilder.__postLogsBuilder($"RegisterCloudBuilder.{method}",
                    r.Success ? action : action + "_ERROR", r.Message, url ?? "", recBy, configuration);
            }
            catch { /* log ล้มเหลวไม่ต้องขวางผลลัพธ์ */ }
        }
    
        private static string ToXml<T>(IEnumerable<T> rows)
        {
            var props = typeof(T).GetProperties();
            var root = new XElement("rows",
                rows.Select(r => new XElement("r",
                    props.Select(p => (p, v: p.GetValue(r)))
                        .Where(x => x.v != null)
                        .Select(x => new XAttribute(x.p.Name,
                            x.v is DateTime d
                                ? d.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture)
                                : Convert.ToString(x.v, CultureInfo.InvariantCulture))))));
            return root.ToString(SaveOptions.DisableFormatting);
        }

    }

    public class AnswerStrSQL
    {
        // @p1 = JSON รายการลงทะเบียน, @p2 = REC_BY / UPDATE_BY
        public static string strSqlMergeEventDetail()
        {
            return @"
                    SET NOCOUNT ON;
                    DECLARE @x XML = CAST(@p1 AS XML);
                    DECLARE @out TABLE (ACT NVARCHAR(10));

                    ;WITH src AS (
                        SELECT EventId, EmpId, ShiftNew, Status, UpdatedAt
                        FROM (
                            SELECT
                                c.value('@EventId',   'INT')          AS EventId,
                                c.value('@EmpId',     'NVARCHAR(20)') AS EmpId,
                                c.value('@ShiftNew',  'NVARCHAR(50)') AS ShiftNew,
                                c.value('@Status',    'INT')          AS Status,
                                c.value('@UpdatedAt', 'DATETIME2')    AS UpdatedAt,
                                ROW_NUMBER() OVER (PARTITION BY c.value('@EventId','INT'), c.value('@EmpId','NVARCHAR(20)')
                                                ORDER BY c.value('@UpdatedAt','DATETIME2') DESC) AS rn
                            FROM @x.nodes('/rows/r') AS t(c)
                        ) s
                        WHERE rn = 1
                    ),
                    tgt AS (
                        SELECT * FROM dbo.GIFT_HR_EVENT_DETAIL WHERE DELETE_DATE IS NULL
                    )
                    MERGE tgt
                    USING src
                    ON tgt.EVENT_ID = src.EventId AND tgt.EMPID = src.EmpId
                    WHEN MATCHED AND (
                            ISNULL(tgt.SHIFT_NEW, '') <> ISNULL(src.ShiftNew, '')
                        OR ISNULL(tgt.STATUS_GIFT, -1) <> ISNULL(src.Status, -1)
                    ) THEN UPDATE SET
                            SHIFT_NEW   = src.ShiftNew,
                            STATUS_GIFT = src.Status,
                            UPDATE_BY   = @p2,
                            UPDATE_DATE = ISNULL(src.UpdatedAt, GETDATE())
                    WHEN NOT MATCHED BY TARGET THEN
                        INSERT (EVENT_ID, EMPID, SHIFT_NEW, STATUS_GIFT, REC_BY, REC_DATE)
                        VALUES (src.EventId, src.EmpId, src.ShiftNew, src.Status, @p2, ISNULL(src.UpdatedAt, GETDATE()))
                    OUTPUT $action INTO @out;

                    SELECT
                        SUM(CASE WHEN ACT = 'INSERT' THEN 1 ELSE 0 END) AS INSERTED,
                        SUM(CASE WHEN ACT = 'UPDATE' THEN 1 ELSE 0 END) AS UPDATED
                    FROM (SELECT ACT FROM @out UNION ALL SELECT NULL) z;";
        }

        public static string strSqlMergeEventAnswer()
        {
             return @"
                    SET NOCOUNT ON;
                    DECLARE @x XML = CAST(@p1 AS XML);
                    DECLARE @out TABLE (ACT NVARCHAR(10));

                    ;WITH raw AS (
                        SELECT
                            c.value('@EventId',    'INT')           AS EventId,
                            c.value('@EmpId',      'NVARCHAR(20)')  AS EmpId,
                            c.value('@QuestionNo', 'INT')           AS QuestionNo,
                            c.value('@Answer',     'NVARCHAR(MAX)') AS Answer,
                            c.value('@UpdatedAt',  'DATETIME2')     AS UpdatedAt
                        FROM @x.nodes('/rows/r') AS t(c)
                    ),
                    src AS (
                        SELECT EventId, EmpId, QuestionId, Answer, UpdatedAt
                        FROM (
                            SELECT r.EventId, r.EmpId, q.ID AS QuestionId, r.Answer, r.UpdatedAt,
                                ROW_NUMBER() OVER (PARTITION BY r.EventId, r.EmpId, q.ID ORDER BY r.UpdatedAt DESC) AS rn
                            FROM raw r
                            INNER JOIN dbo.GIFT_HR_EVENT_QUESTION q
                                    ON q.EVENT_ID = r.EventId
                                AND q.QUESTION_NO = r.QuestionNo
                                AND q.FLAG = 1
                        ) s
                        WHERE rn = 1
                    )
                    MERGE dbo.GIFT_HR_EVENT_ANSWER AS tgt
                    USING src
                    ON tgt.EVENT_ID = src.EventId AND tgt.EMP_ID = src.EmpId AND tgt.QUESTION_ID = src.QuestionId
                    WHEN MATCHED AND ISNULL(tgt.ANSWER, N'') <> ISNULL(src.Answer, N'') THEN UPDATE SET
                            ANSWER   = src.Answer,
                            REC_BY   = @p2,
                            REC_DATE = ISNULL(src.UpdatedAt, GETDATE())
                    WHEN NOT MATCHED BY TARGET THEN
                        INSERT (EVENT_ID, EMP_ID, QUESTION_ID, ANSWER, REC_BY, REC_DATE)
                        VALUES (src.EventId, src.EmpId, src.QuestionId, src.Answer, @p2, ISNULL(src.UpdatedAt, GETDATE()))
                    OUTPUT $action INTO @out;

                    SELECT
                        SUM(CASE WHEN ACT = 'INSERT' THEN 1 ELSE 0 END) AS INSERTED,
                        SUM(CASE WHEN ACT = 'UPDATE' THEN 1 ELSE 0 END) AS UPDATED
                    FROM (SELECT ACT FROM @out UNION ALL SELECT NULL) z;";
        }

        public static string strSqlFetchAnswerEvents()
        {
            return @"
                    SELECT
                        EM.ID,
                        EM.EVENT_NAME,
                        EM.REC_DATE,
                        ISNULL(Q.QUESTION_COUNT, 0) AS QUESTION_COUNT,
                        ISNULL(D.REGISTERED, 0)     AS REGISTERED,
                        ISNULL(D.RECEIVED, 0)       AS RECEIVED
                    FROM dbo.GIFT_HR_EVENT_MAIN EM
                    OUTER APPLY (
                        SELECT COUNT(*) AS QUESTION_COUNT
                        FROM dbo.GIFT_HR_EVENT_QUESTION
                        WHERE EVENT_ID = EM.ID AND FLAG = 1
                    ) Q
                    OUTER APPLY (
                        SELECT COUNT(*) AS REGISTERED,
                            SUM(CASE WHEN STATUS_GIFT = 2 THEN 1 ELSE 0 END) AS RECEIVED
                        FROM dbo.GIFT_HR_EVENT_DETAIL
                        WHERE EVENT_ID = EM.ID AND DELETE_DATE IS NULL
                    ) D
                    WHERE EM.DELETE_DATE IS NULL
                    ORDER BY EM.ID DESC;";
        }

        public static string strSqlFetchAnswerQuestions()
        {
            return @"
            SELECT ID, QUESTION_NO, QUESTION
            FROM dbo.GIFT_HR_EVENT_QUESTION
            WHERE EVENT_ID = @p1 AND FLAG = 1
            ORDER BY QUESTION_NO;";
        }

        public static string strSqlFetchAnswerEmployees()
        {
            return @"
            SELECT D.EMPID, EI.EMP_NAME, D.SHIFT_NEW, ISNULL(D.STATUS_GIFT, 1) AS STATUS_GIFT
            FROM dbo.GIFT_HR_EVENT_DETAIL D
            LEFT JOIN dbo.HR_HBD_EMPLOYEE_INFO EI ON EI.EMP_ID = D.EMPID
            WHERE D.EVENT_ID = @p1 AND D.DELETE_DATE IS NULL
            ORDER BY D.EMPID;";
        }

        public static string strSqlFetchAnswerValues()
        {
            return @"
            SELECT EMP_ID, QUESTION_ID, ANSWER
            FROM dbo.GIFT_HR_EVENT_ANSWER
            WHERE EVENT_ID = @p1;";
        }

        public static string strSqlFetchAnswerSchedules()
        {
            return @"
                SELECT CASE S.SHIFT_WORK WHEN 1 THEN 'DAY' WHEN 2 THEN 'A' WHEN 3 THEN 'B' WHEN 4 THEN 'C' END AS SHIFT,
                    CONVERT(VARCHAR(10), S.SCHEDULE_DATE, 23) AS SCHEDULE_DATE,
                    CONVERT(VARCHAR(5), S.START_TIME, 108)    AS START_TIME,
                    CONVERT(VARCHAR(5), S.END_TIME, 108)      AS END_TIME
                FROM dbo.GIFT_HR_EVENT_SCHEDULE S
                WHERE S.EVENT_ID = @p1
                AND S.DELETE_DATE IS NULL
                ORDER BY S.SHIFT_WORK;";
        }
    
    }
}