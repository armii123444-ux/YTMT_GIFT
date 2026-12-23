using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Threading.Tasks;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using YTMT_GIFT.Models;

namespace YTMT_GIFT.Component
{
    public class LogsBuilder
    {
        public static async Task<bool> __postLogsBuilder(string? header, string? action, string? detail,
                                                string? link, string? rec_by, IConfiguration configuration)
        {
            var result = await new LogData().PostLogs(header, action, detail, link, rec_by, configuration);
            return result;
        }

        public static Task<List<LogsModel>> fetchLogsBuilder(DateTime? dateFrom, DateTime? dateTo, string? header, string? keyword, IConfiguration configuration) => LogData.fetchLogsData(dateFrom, dateTo, header, keyword, configuration);
        public static Task<List<string>> fetchLogHeadersBuilder(IConfiguration configuration) => LogData.fetchLogHeadersData(configuration);

    }

    public class LogData
    {
        // ===== แบบเต็ม =====
        public  async Task<bool> PostLogs(string? header, string? action, string? detail,
                                                string? link, string? rec_by, IConfiguration configuration)
        {
            bool rst = false;
            var sqlHelper = new Connection(configuration);
            string sqlstr = LogStrSQL.strSqlInsertLogs();

            var param = new List<SqlParameter>
            {
                new SqlParameter("@p1", string.IsNullOrEmpty(header) ? DBNull.Value : header.Trim()),
                new SqlParameter("@p2", string.IsNullOrEmpty(action) ? DBNull.Value : Cut(action.Trim().ToUpper(), 50)),
                new SqlParameter("@p3", string.IsNullOrEmpty(detail) ? DBNull.Value : detail),
                new SqlParameter("@p4", string.IsNullOrEmpty(link)   ? DBNull.Value : link.Trim()),
                new SqlParameter("@p5", string.IsNullOrEmpty(rec_by) ? "SYSTEM" : Cut(rec_by.Trim(), 150))
            };

            rst = await sqlHelper.ExecuteSql(sqlstr, rst, param);

            return rst;
        }

        // ===== แบบเดิม (ExecuteSql และจุดอื่นที่เรียกอยู่แล้ว ไม่ต้องแก้) =====
        // level: 0 = ERROR, 1 = WARNING, อื่นๆ = INFO
        public  async Task PostLogs(string action, string message, int level, IConfiguration configuration)
        {
            string logAction = level switch
            {
                0 => "ERROR",
                1 => "WARNING",
                _ => "INFO"
            };

            await PostLogs(action, logAction, message, null, "SYSTEM", configuration);
        }

        private  string Cut(string value, int max) =>
            value.Length > max ? value.Substring(0, max) : value;

            public static async Task<List<LogsModel>> fetchLogsData(
                DateTime? dateFrom, DateTime? dateTo, string? header, string? keyword, IConfiguration configuration)
            {
                var sqlHelper = new Connection(configuration);

                var param = new List<SqlParameter>
                {
                    new("@p1", SqlDbType.Date)          { Value = (object?)dateFrom?.Date ?? DBNull.Value },
                    new("@p2", SqlDbType.Date)          { Value = (object?)dateTo?.Date   ?? DBNull.Value },
                    new("@p3", SqlDbType.NVarChar, 150) { Value = string.IsNullOrWhiteSpace(header)  ? DBNull.Value : header.Trim() },
                    new("@p4", SqlDbType.NVarChar, 200) { Value = string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim() }
                };

                DataTable dt = await sqlHelper.QueryTable(LogStrSQL.strSqlFetchLogs(), param);

                return dt.AsEnumerable().Select(r => new LogsModel
                {
                    Id        = Convert.ToInt32(r["ID"]),
                    Header    = r["LOGS_HEADER"]?.ToString(),
                    Action    = r["LOGS_ACTION"]?.ToString(),
                    Detail    = r["LOGS_DETAIL"]?.ToString(),
                    Link      = r["LOGS_LINK"]?.ToString(),
                    RecBy     = r["REC_BY"]?.ToString(),
                    RecByName = r["REC_BY_NAME"]?.ToString(),
                    RecDate   = r["REC_DATE"] == DBNull.Value
                                    ? null
                                    : Convert.ToDateTime(r["REC_DATE"]).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    Level     = r["LOGS_LEVEL"]?.ToString() ?? "INFO"
                }).ToList();
            }

            public static async Task<List<string>> fetchLogHeadersData(IConfiguration configuration)
            {
                var sqlHelper = new Connection(configuration);
                DataTable dt = await sqlHelper.QueryTable(LogStrSQL.strSqlFetchLogHeaders(), new List<SqlParameter>());

                return dt.AsEnumerable()
                        .Select(r => r["LOGS_HEADER"]?.ToString() ?? "")
                        .Where(h => h != "")
                        .ToList();
            }
    
    }
        

    public class LogStrSQL
    {
        // @p1 LOGS_HEADER, @p2 LOGS_ACTION, @p3 LOGS_DETAIL, @p4 LOGS_LINK, @p5 REC_BY
        public static string strSqlInsertLogs()
        {
            return @"
                INSERT INTO [ITDB].[dbo].[GIFT_HR_EVENT_LOGS]
                    ([LOGS_HEADER], [LOGS_ACTION], [LOGS_DETAIL], [LOGS_LINK], [REC_BY], [REC_DATE])
                VALUES
                    (@p1, @p2, @p3, @p4, @p5, GETDATE());
            ";
        }

        // @p1 = วันที่เริ่ม, @p2 = วันที่สิ้นสุด, @p3 = LOGS_HEADER, @p4 = คำค้น (ส่ง NULL = ไม่กรอง)
        public static string strSqlFetchLogs()
        {
            return @"
                SELECT TOP (5000)
                    L.ID,
                    L.LOGS_HEADER,
                    L.LOGS_ACTION,
                    L.LOGS_DETAIL,
                    L.LOGS_LINK,
                    L.REC_BY,
                    ISNULL(NULLIF(LTRIM(RTRIM(EI.EMP_NAME)), ''), L.REC_BY) AS REC_BY_NAME,
                    L.REC_DATE,
                    CASE
                        WHEN L.LOGS_ACTION LIKE '%ERROR%'   THEN 'ERROR'
                        WHEN L.LOGS_ACTION LIKE '%WARNING%' THEN 'WARNING'
                        ELSE 'INFO'
                    END AS LOGS_LEVEL
                FROM [ITDB].[dbo].[GIFT_HR_EVENT_LOGS] L
                LEFT JOIN [ITDB].[dbo].[HR_HBD_EMPLOYEE_INFO] EI
                       ON EI.EMP_ID = L.REC_BY
                WHERE (@p1 IS NULL OR L.REC_DATE >= @p1)
                  AND (@p2 IS NULL OR L.REC_DATE <  DATEADD(DAY, 1, @p2))
                  AND (@p3 IS NULL OR L.LOGS_HEADER = @p3)
                  AND (@p4 IS NULL
                       OR L.LOGS_DETAIL LIKE '%' + @p4 + '%'
                       OR L.LOGS_ACTION LIKE '%' + @p4 + '%'
                       OR L.REC_BY      LIKE '%' + @p4 + '%'
                       OR EI.EMP_NAME   LIKE '%' + @p4 + '%')
                ORDER BY L.REC_DATE DESC, L.ID DESC;";
        }

        public static string strSqlFetchLogHeaders()
        {
            return @"
                SELECT DISTINCT LOGS_HEADER
                FROM [ITDB].[dbo].[GIFT_HR_EVENT_LOGS]
                WHERE LOGS_HEADER IS NOT NULL AND LOGS_HEADER <> ''
                ORDER BY LOGS_HEADER;";
        }
    }
}