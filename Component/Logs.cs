using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Threading.Tasks;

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
    }

    public class LogData
    {
        // ===== แบบเต็ม =====
        public  async Task<bool> PostLogs(string? header, string? action, string? detail,
                                                string? link, string? rec_by, IConfiguration configuration)
        {
            bool rst = false;
            var sqlHelper = new Connection(configuration);
            string sqlstr = new LogStrSQL().strSqlInsertLogs();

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
    
    }

    public class LogStrSQL
    {
        // @p1 LOGS_HEADER, @p2 LOGS_ACTION, @p3 LOGS_DETAIL, @p4 LOGS_LINK, @p5 REC_BY
        public string strSqlInsertLogs()
        {
            return @"
                INSERT INTO [ITDB].[dbo].[GIFT_HR_EVENT_LOGS]
                    ([LOGS_HEADER], [LOGS_ACTION], [LOGS_DETAIL], [LOGS_LINK], [REC_BY], [REC_DATE])
                VALUES
                    (@p1, @p2, @p3, @p4, @p5, GETDATE());
            ";
        }
    }
}