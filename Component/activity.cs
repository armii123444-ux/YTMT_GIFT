using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.DirectoryServices;
using System.Data;
using YTMT_GIFT.Models;
using Microsoft.Data.SqlClient;
using System.Text;
using System.Globalization;

namespace YTMT_GIFT.Component
{
    public class ActivityBuilder
    {
        public static async Task<List<ShiftModel>> GetShiftBuild( IConfiguration configuration)
        {
            var result = await new ActivityData().__fetchShiftData( configuration);
            return result;
        }
        public static async Task<List<MasterModel>> __fetchMasterBuild(int flag, IConfiguration configuration)
        {
            var result = await new ActivityData().__fetchMasterData( flag, configuration);
            return result;
        }

        public static async Task<List<DataModel>> __fetchDataBuild( IConfiguration configuration)
        {
            var result = await new ActivityData().__fetchData( configuration);
            return result;
        }

        public static async Task<int> __addActivityBuild(AddActivityModel model, IConfiguration configuration)
        {
            var result = await new ActivityData().__addActivityData(model, configuration);
            return result;
        }

        public static Task<ActivityDetailDto?> __getActivityDetailBuild(int id, IConfiguration c) => new ActivityData().__getActivityDetail(id, c);
        public static Task<int> __updateActivityBuild(AddActivityModel m, IConfiguration c) => new ActivityData().__updateActivityData(m, c);
        public static Task<bool> __deleteActivityBuild(int id, string? recBy, IConfiguration c) => new ActivityData().__deleteActivityData(id, recBy, c);
    }

    public class ActivityData
    {

        public async Task<List<ShiftModel>> __fetchShiftData(
            IConfiguration configuration
        )
        {
            var sqlHelper = new Connection(configuration);
            string sqlstr = ActivityStrSQL.__fetchShiftSQL();

            var param = new Dictionary<string, object?>();

            List<ShiftModel> lst = await sqlHelper.ExecuteListAsync(
                    sqlText: sqlstr,
                    parameters: param,
                    timeoutSeconds: 10,
                    mapRow: dr => new ShiftModel
                    {
                        ID = int.TryParse(sqlHelper.DataCols(dr, "ID"), out var id) ? id : (int?)null,
                        SHIFT_NAME = sqlHelper.DataCols(dr, "SHIFT_NAME"),
                        REC_BY = sqlHelper.DataCols(dr, "REC_BY"),
                        REC_DATE = DateTime.TryParse(sqlHelper.DataCols(dr, "REC_DATE"), out var recDate) ? recDate : (DateTime?)null,
                        MODIFY_BY = sqlHelper.DataCols(dr, "MODIFY_BY"),
                        MODIFY_DATE = DateTime.TryParse(sqlHelper.DataCols(dr, "MODIFY_DATE"), out var modifyDate) ? modifyDate : (DateTime?)null,
                        FLAG = int.TryParse(sqlHelper.DataCols(dr, "FLAG"), out var flag) ? flag : (int?)null,
                    });
                return lst;
        }

        public async Task<List<MasterModel>> __fetchMasterData(
            int flag,IConfiguration configuration
        )
        {
            var sqlHelper = new Connection(configuration);
            string sqlstr = ActivityStrSQL.__fetchMasterSQL();

            var param = new Dictionary<string, object?>()
            {
                { "@p1", flag }
            };

            List<MasterModel> lst = await sqlHelper.ExecuteListAsync(
                    sqlText: sqlstr,
                    parameters: param,
                    timeoutSeconds: 10,
                    mapRow: dr => new MasterModel
                    {
                        ID = int.TryParse(sqlHelper.DataCols(dr, "ID"), out var id) ? id : (int?)null,
                        KEY_STRING = sqlHelper.DataCols(dr, "KEY_STRING"),
                        KEY_VALUE = sqlHelper.DataCols(dr, "KEY_VALUE"),
                        REC_BY = sqlHelper.DataCols(dr, "REC_BY"),
                        REC_DATE = sqlHelper.DataCols(dr, "REC_DATE"),
                        UPDATE_BY = sqlHelper.DataCols(dr, "UPDATE_BY"),
                        UPDATE_DATE = sqlHelper.DataCols(dr, "UPDATE_DATE"),
                        FLAG = int.TryParse(sqlHelper.DataCols(dr, "FLAG"), out var flag) ? flag : (int?)null,
                    });
                return lst;
        }


        public async Task<List<DataModel>> __fetchData(
            IConfiguration configuration
        )
        {
            var sqlHelper = new Connection(configuration);
            string sqlstr = ActivityStrSQL.__fetchDataSQL();

            var param = new Dictionary<string, object?>();

            List<DataModel> lst = await sqlHelper.ExecuteListAsync(
                    sqlText: sqlstr,
                    parameters: param,
                    timeoutSeconds: 10,
                    mapRow: dr => new DataModel
                    {
                        ID = int.TryParse(sqlHelper.DataCols(dr, "ID"), out var id) ? id : (int?)null,
                        EVENT_NAME = sqlHelper.DataCols(dr, "EVENT_NAME"),
                        SCHEDULE_CODE = sqlHelper.DataCols(dr, "SCHEDULE_CODE"),
                        EVENT_ADDITIONAL = sqlHelper.DataCols(dr, "EVENT_ADDITIONAL"),
                        KEY_QRCODE = sqlHelper.DataCols(dr, "KEY_QRCODE"),
                        REC_BY = sqlHelper.DataCols(dr, "REC_BY"),
                        REC_DATE = sqlHelper.DataCols(dr, "REC_DATE"),
                        UPDATE_BY = sqlHelper.DataCols(dr, "UPDATE_BY"),
                        UPDATE_DATE = sqlHelper.DataCols(dr, "UPDATE_DATE"),
                        DELETE_BY = sqlHelper.DataCols(dr, "DELETE_BY"),
                        DELETE_DATE = sqlHelper.DataCols(dr, "DELETE_DATE"),
                        UPDATE_NAME = sqlHelper.DataCols(dr, "UPDATE_NAME"),
                        REC_NAME = sqlHelper.DataCols(dr, "EMP_NAME"),
                    });
                return lst;
        }

        public async Task<int> __addActivityData(AddActivityModel model, IConfiguration configuration)
        {
            var sqlHelper = new Connection(configuration);
            var sqlString = new ActivityStrSQL();

            // ===== 1) EVENT_MAIN =====
            var sb = new StringBuilder();
            sb.Append(sqlString.strSqlInsertEventMain());

            var param = new List<SqlParameter>
            {
                new SqlParameter("@p1", string.IsNullOrEmpty(model.EVENT_NAME) ? DBNull.Value : model.EVENT_NAME.Trim()+"|"+(string.IsNullOrEmpty(model.EVENT_NAME_EN) ? DBNull.Value : model.EVENT_NAME_EN.Trim())),
                new SqlParameter("@p2", model.EVENT_ADDITIONAL),
                new SqlParameter("@p3", Guid.NewGuid().ToString("N")),   // KEY_QRCODE
                new SqlParameter("@p4", string.IsNullOrEmpty(model.REC_BY) ? DBNull.Value : model.REC_BY.Trim())
            };

            // ===== 2) EVENT_SCHEDULE =====
            for (int i = 0; i < model.Schedules.Count; i++)
            {
                var s = model.Schedules[i];
                sb.Append(sqlString.strSqlInsertEventSchedule(i));

                param.Add(new SqlParameter($"@s{i}_1", s.SCHEDULE_DATE.HasValue ? s.SCHEDULE_DATE.Value.Date : DBNull.Value));
                param.Add(new SqlParameter($"@s{i}_2", s.SHIFT_WORK.HasValue ? s.SHIFT_WORK.Value : DBNull.Value));
                param.Add(new SqlParameter($"@s{i}_3", TimeSpan.TryParse(s.START_TIME, CultureInfo.InvariantCulture, out var st) ? (object)st : DBNull.Value));
                param.Add(new SqlParameter($"@s{i}_4", TimeSpan.TryParse(s.END_TIME,   CultureInfo.InvariantCulture, out var et) ? (object)et : DBNull.Value));
            }

            // ===== 3) GIFT_HR_EVENT_QUESTION =====
            int qIndex = 0;

            // 3.1 คำมั่นสัญญา (ถ้าติ๊ก) → QUESTION_NO = 1 เสมอ
            if (model.EVENT_ADDITIONAL)
            {
                sb.Append(sqlString.strSqlInsertEventQuestion(qIndex));

                param.Add(new SqlParameter($"@q{qIndex}_1", "คำมั่นสัญญา"));
                param.Add(new SqlParameter($"@q{qIndex}_2", model.PROMISE_SIZE_DIGITS ?? 100));
                param.Add(new SqlParameter($"@q{qIndex}_3", true));
                param.Add(new SqlParameter($"@q{qIndex}_4", qIndex + 1));   // QUESTION_NO

                qIndex++;
            }

            // 3.2 คำถามเพิ่มเติม → ต่อเลขข้อจากคำมั่นสัญญา
            foreach (var q in model.Questions)
            {
                sb.Append(sqlString.strSqlInsertEventQuestion(qIndex));

                param.Add(new SqlParameter($"@q{qIndex}_1", string.IsNullOrEmpty(q.QUESTION) ? DBNull.Value : (object)q.QUESTION.Trim()));
                param.Add(new SqlParameter($"@q{qIndex}_2", q.SIZE_DIGITS ?? 100));
                param.Add(new SqlParameter($"@q{qIndex}_3", q.SEQ_QUSETION ?? false));
                param.Add(new SqlParameter($"@q{qIndex}_4", qIndex + 1));   // QUESTION_NO

                qIndex++;
            }

            sb.Append(sqlString.strSqlInsertEventTarget());

               // ===== 4) คืนค่า EVENT_ID =====
                sb.Append(" SELECT @EVENT_ID;");                                                          // ← เพิ่ม
                return await sqlHelper.ExecuteScalarSql(configuration, sb.ToString(), param);        // ← เดิม ExecuteSql
        }

    
        public async Task<ActivityDetailDto?> __getActivityDetail(int id, IConfiguration configuration)
        {
            var sqlString = new ActivityStrSQL();
            var inv = CultureInfo.InvariantCulture;
            var sqlHelper = new Connection(configuration);


            // หนึ่ง List ต่อหนึ่ง query (SqlParameter ใช้ซ้ำข้าม command ไม่ได้)
            var main = await sqlHelper.QueryTable(sqlString.__fetchActivityMainSQL(),
                            new List<SqlParameter> { new SqlParameter("@p1", id) });
            if (main.Rows.Count == 0) return null;

            var sch =  await sqlHelper.QueryTable(sqlString.__fetchActivityScheduleSQL(),
                            new List<SqlParameter> { new SqlParameter("@p1", id) });

            var qs = await sqlHelper.QueryTable(sqlString.__fetchActivityQuestionSQL(),
                            new List<SqlParameter> { new SqlParameter("@p1", id) });

            bool additional = main.Rows[0]["EVENT_ADDITIONAL"] != DBNull.Value && Convert.ToBoolean(main.Rows[0]["EVENT_ADDITIONAL"]);

            var questions = qs.Rows.Cast<DataRow>().Select(r => new ActivityQuestionDto
            {
                Id         = Convert.ToInt32(r["ID"]),
                Question   = r["QUESTION"]?.ToString() ?? "",
                SizeDigits = r["SIZE_DIGITS"] == DBNull.Value ? 100 : Convert.ToInt32(r["SIZE_DIGITS"]),
                Required   = r["SEQ_QUSETION"] != DBNull.Value && Convert.ToBoolean(r["SEQ_QUSETION"]),
                QuestionNo = Convert.ToInt32(r["QUESTION_NO"])
            }).ToList();

            var promise = additional ? questions.FirstOrDefault(q => q.QuestionNo == 1) : null;

            return new ActivityDetailDto
            {
                Id              = id,
                EventName       = main.Rows[0]["EVENT_NAME"]?.ToString() ?? "",
                EventAdditional = additional,
                Promise         = promise,
                Schedules = sch.Rows.Cast<DataRow>().Select(r => new ActivityScheduleDto
                {
                    ShiftWork    = Convert.ToInt32(r["SHIFT_WORK"]),
                    ScheduleDate = r["SCHEDULE_DATE"] == DBNull.Value ? "" : Convert.ToDateTime(r["SCHEDULE_DATE"]).ToString("yyyy-MM-dd", inv),
                    StartTime    = r["START_TIME"] == DBNull.Value ? "" : ((TimeSpan)r["START_TIME"]).ToString(@"hh\:mm", inv),
                    EndTime      = r["END_TIME"]   == DBNull.Value ? "" : ((TimeSpan)r["END_TIME"]).ToString(@"hh\:mm", inv)
                }).ToList(),
                Questions = questions.Where(q => promise == null || q.Id != promise.Id).ToList()
            };
        }

        // ===== แก้ไขกิจกรรม =====
        public async Task<int> __updateActivityData(AddActivityModel model, IConfiguration configuration)
        {
            var sqlHelper = new Connection(configuration);

            var sqlString = new ActivityStrSQL();


            // ===== 1) EVENT_MAIN =====
            var sb = new StringBuilder();
            sb.Append(sqlString.strSqlUpdateEventMain());

            var param = new List<SqlParameter>
            {
                new SqlParameter("@p0", model.ID!.Value),   // EVENT_ID
                new SqlParameter("@p1", string.IsNullOrEmpty(model.EVENT_NAME) ? DBNull.Value : model.EVENT_NAME.Trim()+"|"+(string.IsNullOrEmpty(model.EVENT_NAME_EN) ? DBNull.Value : model.EVENT_NAME_EN.Trim())),
                new SqlParameter("@p2", model.EVENT_ADDITIONAL),
                new SqlParameter("@p4", string.IsNullOrEmpty(model.REC_BY) ? DBNull.Value : model.REC_BY.Trim())   // UPDATE_BY
            };

            // ===== 2) EVENT_SCHEDULE: ลบของเดิม แล้ว insert ใหม่ =====
            sb.Append(sqlString.strSqlDeleteEventSchedule());

            for (int i = 0; i < model.Schedules.Count; i++)
            {
                var s = model.Schedules[i];
                sb.Append(sqlString.strSqlInsertEventSchedule(i));

                param.Add(new SqlParameter($"@s{i}_1", s.SCHEDULE_DATE.HasValue ? s.SCHEDULE_DATE.Value.Date : DBNull.Value));
                param.Add(new SqlParameter($"@s{i}_2", s.SHIFT_WORK.HasValue ? s.SHIFT_WORK.Value : DBNull.Value));
                param.Add(new SqlParameter($"@s{i}_3", TimeSpan.TryParse(s.START_TIME, CultureInfo.InvariantCulture, out var st) ? (object)st : DBNull.Value));
                param.Add(new SqlParameter($"@s{i}_4", TimeSpan.TryParse(s.END_TIME,   CultureInfo.InvariantCulture, out var et) ? (object)et : DBNull.Value));
            }

            // ===== 3) GIFT_HR_EVENT_QUESTION =====
            sb.Append(sqlString.strSqlDisableEventQuestion());
            int qIndex = 0;

            // 3.1 คำมั่นสัญญา → QUESTION_NO = 1 เสมอ
            if (model.EVENT_ADDITIONAL)
            {
                sb.Append(model.PROMISE_QUESTION_ID > 0
                    ? sqlString.strSqlUpdateEventQuestion(qIndex)
                    : sqlString.strSqlInsertEventQuestion(qIndex));

                param.Add(new SqlParameter($"@q{qIndex}_1", "คำมั่นสัญญา"));
                param.Add(new SqlParameter($"@q{qIndex}_2", model.PROMISE_SIZE_DIGITS ?? 100));
                param.Add(new SqlParameter($"@q{qIndex}_3", true));
                param.Add(new SqlParameter($"@q{qIndex}_4", qIndex + 1));
                if (model.PROMISE_QUESTION_ID > 0)
                    param.Add(new SqlParameter($"@q{qIndex}_5", model.PROMISE_QUESTION_ID.Value));

                qIndex++;
            }

            // 3.2 คำถามเพิ่มเติม: มี ID = แก้ข้อเดิม, ไม่มี ID = ข้อใหม่
            foreach (var q in model.Questions)
            {
                sb.Append(q.ID > 0
                    ? sqlString.strSqlUpdateEventQuestion(qIndex)
                    : sqlString.strSqlInsertEventQuestion(qIndex));

                param.Add(new SqlParameter($"@q{qIndex}_1", string.IsNullOrEmpty(q.QUESTION) ? DBNull.Value : (object)q.QUESTION.Trim()));
                param.Add(new SqlParameter($"@q{qIndex}_2", q.SIZE_DIGITS ?? 100));
                param.Add(new SqlParameter($"@q{qIndex}_3", q.SEQ_QUSETION ?? false));
                param.Add(new SqlParameter($"@q{qIndex}_4", qIndex + 1));
                if (q.ID > 0)
                    param.Add(new SqlParameter($"@q{qIndex}_5", q.ID.Value));

                qIndex++;
            }

            // ===== 4) คืนค่า EVENT_ID =====
            sb.Append(sqlString.strSqlSelectEventId());
            return await sqlHelper.ExecuteScalarSql(configuration, sb.ToString(), param);
        }

        public async Task<bool> __deleteActivityData(int id, string? recBy, IConfiguration configuration)
        {
            bool rst = false;
            var sqlHelper = new Connection(configuration);
            var sqlString = new ActivityStrSQL();

            var param = new List<SqlParameter>
            {
                new SqlParameter("@p1", id),
                new SqlParameter("@p2", string.IsNullOrEmpty(recBy) ? DBNull.Value : recBy.Trim())
            };

            rst = await sqlHelper.ExecuteSql(sqlString.strSqlDeleteEventMain(), rst, param);
            return rst;
        }
    
    }

    public class ActivityStrSQL
    {
        public static string __fetchShiftSQL()
        {
            return $@"SELECT  [ID]
                        ,[SHIFT_NAME]
                        ,[REC_BY]
                        ,[REC_DATE]
                        ,[MODIFY_BY]
                        ,[MODIFY_DATE]
                        ,[FLAG]
                    FROM [ITDB].[dbo].[HR_HBD_SHIFT] 
                    WHERE FLAG = 0;";
        }
        public static string __fetchMasterSQL()
        {
            return $@"SELECT [ID]
                        ,[KEY_STRING]
                        ,[KEY_VALUE]
                        ,[REC_BY]
                        ,[REC_DATE]
                        ,[UPDATE_BY]
                        ,[UPDATE_DATE]
                        ,[FLAG]
                    FROM [ITDB].[dbo].[GIFT_HR_EVENT_MASTER]
                    WHERE FLAG = @p1;";
        }
        public static string __fetchDataSQL()
        {
            return $@"SELECT EM.[ID]
                        ,EM.[EVENT_NAME]
                        ,EM.[SCHEDULE_CODE]
                        ,EM.[EVENT_ADDITIONAL]
                        ,EM.[KEY_QRCODE]
                        ,EM.[REC_BY]
                        ,EM.[REC_DATE]
                        ,EM.[UPDATE_BY]
                        ,EM.[UPDATE_DATE]
                        ,EM.[DELETE_BY]
                        ,EM.[DELETE_DATE]
                        ,ISNULL(EI.EMP_NAME, EM.REC_BY)    AS EMP_NAME
                        ,ISNULL(EU.EMP_NAME, EM.UPDATE_BY) AS UPDATE_NAME
                    FROM [ITDB].[dbo].[GIFT_HR_EVENT_MAIN] AS EM
                    LEFT JOIN [ITDB].[dbo].[HR_HBD_EMPLOYEE_INFO] AS EI ON EI.EMP_ID = EM.REC_BY
                    LEFT JOIN [ITDB].[dbo].[HR_HBD_EMPLOYEE_INFO] AS EU ON EU.EMP_ID = EM.UPDATE_BY
                WHERE EM.[DELETE_DATE] IS NULL
                ORDER BY EM.[REC_DATE] DESC;";
        }

        // ---------- GIFT_HR_EVENT_MAIN ----------
        // @p1 EVENT_NAME, @p2 EVENT_ADDITIONAL, @p3 KEY_QRCODE, @p4 REC_BY
        public string strSqlInsertEventMain()
        {
            return @"
                DECLARE @EVENT_ID INT;

                INSERT INTO [ITDB].[dbo].[GIFT_HR_EVENT_MAIN]
                    ([EVENT_NAME], [EVENT_ADDITIONAL], [KEY_QRCODE],
                    [REC_BY], [REC_DATE], [UPDATE_BY], [UPDATE_DATE])
                VALUES
                    (@p1, @p2, @p3, @p4, GETDATE(), @p4, GETDATE());

                SET @EVENT_ID = SCOPE_IDENTITY();
            ";
        }

        // ---------- GIFT_HR_EVENT_SCHEDULE (1 แถว/กะ) ----------
        // @s{i}_1 SCHEDULE_DATE, @s{i}_2 SHIFT_WORK, @s{i}_3 START_TIME, @s{i}_4 END_TIME
        public string strSqlInsertEventSchedule(int i)
        {
            return $@"
                INSERT INTO [ITDB].[dbo].[GIFT_HR_EVENT_SCHEDULE]
                    ([SCHEDULE_DATE], [EVENT_ID], [SHIFT_WORK],
                    [REC_BY], [REC_DATE], [UPDATE_BY], [UPDATE_DATE] ,[START_TIME], [END_TIME])
                VALUES
                    (@s{i}_1, @EVENT_ID, @s{i}_2, @p4, GETDATE(), @p4, GETDATE(), @s{i}_3, @s{i}_4);
            ";
        }
        // ---------- GIFT_HR_EVENT_QUESTION (1 แถว/คำถาม) ----------
        // @q{i}_1 QUESTION, @q{i}_2 SIZE_DIGITS, @q{i}_3 SEQ_QUSETION=ความต้องการในการตอบ, @q{i}_4 QUESTION_NO=เรียงลำดับ
        public string strSqlInsertEventQuestion(int i)
        {
            return $@"
                INSERT INTO [ITDB].[dbo].[GIFT_HR_EVENT_QUESTION]
                    ([EVENT_ID], [QUESTION_NO], [QUESTION], [SIZE_DIGITS], [SEQ_QUSETION],
                    [REC_BY], [REC_DATE], [UPDATE_BY], [UPDATE_DATE], [FLAG])
                VALUES
                    (@EVENT_ID, @q{i}_4, @q{i}_1, @q{i}_2, @q{i}_3, @p4, GETDATE(), @p4, GETDATE(), 1);
            ";
        }

        public static string strSqlFetchEventMain() => @"
            SELECT [ID], [EVENT_NAME]
            FROM [ITDB].[dbo].[GIFT_HR_EVENT_MAIN]
            WHERE [ID] = @p1;";

        public static string strSqlFetchEventQuestion() => @"
            SELECT [ID], [QUESTION], [SIZE_DIGITS], [SEQ_QUSETION] AS SEQ_QUESTION, [QUESTION_NO]
            FROM [ITDB].[dbo].[GIFT_HR_EVENT_QUESTION]
            WHERE [EVENT_ID] = @p1 AND [FLAG] = 1
            ORDER BY [QUESTION_NO], [ID];";

        public static string strSqlFetchEventSchedule() => @"
            SELECT ES.[SHIFT_WORK], ES.[SCHEDULE_DATE], ES.[START_TIME], ES.[END_TIME], HS.[SHIFT_NAME]
            FROM [ITDB].[dbo].[GIFT_HR_EVENT_SCHEDULE] AS ES
            LEFT JOIN [ITDB].[dbo].[HR_HBD_SHIFT] AS HS ON ES.SHIFT_WORK = HS.ID
            WHERE [EVENT_ID] = @p1
            ORDER BY [SCHEDULE_DATE], [SHIFT_WORK];";



        // ===== SELECT: ดึงข้อมูลสำหรับหน้าแก้ไข =====
        public string __fetchActivityMainSQL()
        {
            return @"SELECT ID, EVENT_NAME, EVENT_ADDITIONAL
                    FROM GIFT_HR_EVENT_MAIN
                    WHERE ID = @p1";
        }

        public string __fetchActivityScheduleSQL()
        {
            return @"SELECT SHIFT_WORK, SCHEDULE_DATE, START_TIME, END_TIME
                    FROM GIFT_HR_EVENT_SCHEDULE
                    WHERE EVENT_ID = @p1";
        }

        public string __fetchActivityQuestionSQL()
        {
            return @"SELECT ID, QUESTION, SIZE_DIGITS, SEQ_QUSETION, QUESTION_NO
                    FROM GIFT_HR_EVENT_QUESTION
                    WHERE EVENT_ID = @p1 AND FLAG = 1
                    ORDER BY QUESTION_NO";
        }

        // ===== UPDATE: แก้ไขกิจกรรม =====
        public string strSqlUpdateEventMain()
        {
            return @" SET NOCOUNT ON;
                    DECLARE @EVENT_ID INT = @p0;
                    IF NOT EXISTS (SELECT 1 FROM GIFT_HR_EVENT_MAIN WHERE ID = @EVENT_ID)
                    BEGIN SELECT 0; RETURN; END;

                    UPDATE GIFT_HR_EVENT_MAIN
                        SET EVENT_NAME       = @p1,
                            EVENT_ADDITIONAL = @p2,
                            UPDATE_BY        = @p4,
                            UPDATE_DATE      = GETDATE()
                    WHERE ID = @EVENT_ID; ";
        }

        public string strSqlDeleteEventSchedule()
        {
            return @" UPDATE GIFT_HR_EVENT_SCHEDULE SET DELETE_DATE = GETDATE(), DELETE_BY = @p4 WHERE EVENT_ID = @EVENT_ID; ";
        }

        // ปิดทุกข้อก่อน ข้อที่ส่งมาจะถูกเปิด FLAG กลับใน strSqlUpdateEventQuestion
        public string strSqlDisableEventQuestion()
        {
            return @" UPDATE GIFT_HR_EVENT_QUESTION SET FLAG = 0 WHERE EVENT_ID = @EVENT_ID; ";
        }

        public string strSqlUpdateEventQuestion(int i)
        {
            return $@" UPDATE GIFT_HR_EVENT_QUESTION
                        SET QUESTION     = @q{i}_1,
                            SIZE_DIGITS  = @q{i}_2,
                            SEQ_QUSETION = @q{i}_3,
                            QUESTION_NO  = @q{i}_4,
                            FLAG         = 1
                        WHERE ID = @q{i}_5 AND EVENT_ID = @EVENT_ID; ";
        }

        public string strSqlSelectEventId()
        {
            return " SELECT @EVENT_ID; ";
        }

        public string strSqlDeleteEventMain()
        {
            return @" UPDATE GIFT_HR_EVENT_MAIN
                        SET DELETE_DATE = GETDATE(),
                            DELETE_BY   = @p2
                    WHERE ID = @p1;";
        }

        public string strSqlInsertEventTarget()
        {
            return @"
                INSERT INTO GIFT_HR_EVENT_TARGET (EVENT_ID, EMP_ID, SHIFT_NAME, REC_BY, REC_DATE)
                SELECT @EVENT_ID,
                    LTRIM(RTRIM(EI.EMP_ID)),
                    UPPER(LTRIM(RTRIM(HS.SHIFT_NAME))),
                    @p4,
                    GETDATE()
                FROM HR_HBD_EMPLOYEE_INFO EI
                LEFT JOIN HR_HBD_SHIFT AS HS ON HS.ID = EI.EMP_SHIFT
                WHERE ISNULL(EI.RESIGN, 0) = 0
                AND ISNULL(LTRIM(RTRIM(EI.EMP_ID)), '') <> '';
            ";
        }


    }

// เรียก master จากฐานข้อมูล
    public class MasterConfig
    {
        private readonly Dictionary<string, string?> _values;

        private MasterConfig(Dictionary<string, string?> values) => _values = values;

        // โหลด master ทั้งหมด (FLAG = 1) แล้ว map KEY_STRING → KEY_VALUE
        public static async Task<MasterConfig> LoadAsync(IConfiguration configuration)
        {
            // ← เปลี่ยนเป็น function ที่คุณใช้รัน __fetchMasterSQL
            List<MasterModel> list = await ActivityBuilder.__fetchMasterBuild(0, configuration);

            var dict = list
                .Where(m => !string.IsNullOrWhiteSpace(m.KEY_STRING))
                .GroupBy(m => m.KEY_STRING!.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Last().KEY_VALUE?.Trim(), StringComparer.OrdinalIgnoreCase);

            return new MasterConfig(dict);
        }

        public string? Get(string key, string? defaultValue = null) =>
            _values.TryGetValue(key, out var v) && !string.IsNullOrEmpty(v) ? v : defaultValue;

        public int GetInt(string key, int defaultValue = 0) =>
            int.TryParse(Get(key), out var n) ? n : defaultValue;

        public bool GetBool(string key, bool defaultValue = false)
        {
            var v = Get(key);
            if (v == null) return defaultValue;
            return v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase)
                            || v.Equals("Y", StringComparison.OrdinalIgnoreCase);
        }

        // ใช้เช็กว่ามี key นี้ใน master หรือไม่
        public bool Has(string key) => _values.ContainsKey(key);
    }

}