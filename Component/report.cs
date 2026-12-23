using System.Data;
using Microsoft.Data.SqlClient;
using YTMT_GIFT.Models;
namespace YTMT_GIFT.Component
{
    public class ReportBuilder
    {
        // Add component logic here
        public static Task<List<ReportEventOptionModel>> fetchReportEventOptionsBuilder(int year, int? month, IConfiguration configuration) => ReportData.fetchReportEventOptionsBuilder(year, month, configuration);
        public static Task<ReportDataModel> fetchReportDataBuilder(int year, int? month, int? eventId, IConfiguration configuration) => ReportData.fetchReportDataBuilder(year, month, eventId, configuration);
    }

    public class ReportData
    {
        private static List<SqlParameter> Params(int year, int? month, int? eventId) => new()
        {
            new("@p1", SqlDbType.Int) { Value = year },
            new("@p2", SqlDbType.Int) { Value = (object?)month ?? DBNull.Value },
            new("@p3", SqlDbType.Int) { Value = (object?)eventId ?? DBNull.Value }
        };

        public static async Task<List<ReportEventOptionModel>> fetchReportEventOptionsBuilder(int year, int? month, IConfiguration configuration)
        {
            var sqlHelper = new Connection(configuration);
            DataTable dt = await sqlHelper.QueryTable(ReportStrSQL.strSqlFetchReportEventOptions(), Params(year, month, null));

            return dt.AsEnumerable().Select(r => new ReportEventOptionModel
            {
                Id   = r.Field<int>("ID"),
                Name = r.Field<string?>("EVENT_NAME")
            }).ToList();
        }

        public static async Task<ReportDataModel> fetchReportDataBuilder(int year, int? month, int? eventId, IConfiguration configuration)
        {
            var sqlHelper = new Connection(configuration);

            DataTable dtEv  = await sqlHelper.QueryTable(ReportStrSQL.strSqlFetchReportEvents(),    Params(year, month, eventId));
            DataTable dtSch = await sqlHelper.QueryTable(ReportStrSQL.strSqlFetchReportSchedules(), Params(year, month, eventId));
            DataTable dtRow = await sqlHelper.QueryTable(ReportStrSQL.strSqlFetchReportRows(),      Params(year, month, eventId));

            // { EVENT_ID: { DAY: '2026-12-20', A: ... } }
            var schedMap = dtSch.AsEnumerable()
                .Where(r => r["SHIFT_KEY"] != DBNull.Value)
                .GroupBy(r => r.Field<int>("EVENT_ID"))
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(r => r.Field<string>("SHIFT_KEY")!)
                          .ToDictionary(x => x.Key, x => x.First().Field<string?>("SCHEDULE_DATE")));

            return new ReportDataModel
            {
                Events = dtEv.AsEnumerable().Select(r =>
                {
                    int id = r.Field<int>("ID");
                    return new ReportEventModel
                    {
                        Id        = id,
                        Name      = r.Field<string?>("EVENT_NAME"),
                        RecDate   = r.Field<DateTime?>("REC_DATE"),
                        Schedules = schedMap.TryGetValue(id, out var s) ? s : new()
                    };
                }).ToList(),

                Rows = dtRow.AsEnumerable().Select(r => new ReportRowModel
                {
                    EventId    = r.Field<int>("EVENT_ID"),
                    EventName  = r.Field<string?>("EVENT_NAME"),
                    EmpId      = (r.Field<string?>("EMPID") ?? "").Trim(),
                    Name       = r.Field<string?>("EMP_NAME"),
                    Dept       = r.Field<string?>("DEPT_NAME"),
                    Shift      = r.Field<string?>("SHIFT_NEW")?.Trim(),
                    Status = Convert.ToInt32(r["STATUS_GIFT"]),
                    ReceivedAt = r["RECEIVED_AT"] == DBNull.Value ? null : Convert.ToDateTime(r["RECEIVED_AT"])
                }).ToList()
            };
        }
    }

    public class ReportStrSQL
    {
        // @p1 = ปี (ค.ศ.), @p2 = เดือน (NULL = ทั้งปี), @p3 = EVENT_ID (NULL = ทุกกิจกรรม)
        private const string EventFilter = @"
                                            EM.DELETE_DATE IS NULL
                                            AND YEAR(EM.REC_DATE) = @p1
                                            AND (@p2 IS NULL OR MONTH(EM.REC_DATE) = @p2)
                                            AND (@p3 IS NULL OR EM.ID = @p3)";

        public static string strSqlFetchReportEventOptions()
        {
            return @"
                    SELECT EM.ID, EM.EVENT_NAME
                    FROM dbo.GIFT_HR_EVENT_MAIN EM
                    WHERE" + EventFilter + @"
                    ORDER BY EM.ID DESC;";
        }

        public static string strSqlFetchReportEvents()
        {
            return @"
                    SELECT EM.ID, EM.EVENT_NAME, EM.REC_DATE
                    FROM dbo.GIFT_HR_EVENT_MAIN EM
                    WHERE" + EventFilter + @"
                    ORDER BY EM.ID DESC;";
        }

        public static string strSqlFetchReportSchedules()
        {
            return @"
                    SELECT
                        S.EVENT_ID,
                        CASE CAST(S.SHIFT_WORK AS NVARCHAR(10))
                            WHEN '1' THEN 'DAY' WHEN '2' THEN 'A' WHEN '3' THEN 'B' WHEN '4' THEN 'C'
                        END AS SHIFT_KEY,
                        CONVERT(VARCHAR(10), MIN(S.SCHEDULE_DATE), 23) AS SCHEDULE_DATE
                    FROM dbo.GIFT_HR_EVENT_SCHEDULE S
                    INNER JOIN dbo.GIFT_HR_EVENT_MAIN EM ON EM.ID = S.EVENT_ID
                    WHERE S.DELETE_DATE IS NULL
                    AND S.SCHEDULE_DATE IS NOT NULL
                    AND" + EventFilter + @"
                    GROUP BY S.EVENT_ID, S.SHIFT_WORK;";
        }

        public static string strSqlFetchReportRows()
        {
            return @"
                    WITH E AS (
                        SELECT EM.ID, EM.EVENT_NAME
                        FROM dbo.GIFT_HR_EVENT_MAIN EM
                        WHERE" + EventFilter + @"
                    ),
                    D AS (
                        SELECT D.EVENT_ID,
                            LTRIM(RTRIM(D.EMPID))            AS EMPID,
                            UPPER(LTRIM(RTRIM(D.SHIFT_NEW))) AS SHIFT_NEW,
                            ISNULL(D.STATUS_GIFT, 1)         AS STATUS_GIFT,
                            D.REC_DATE, D.UPDATE_DATE,
                            ROW_NUMBER() OVER (PARTITION BY D.EVENT_ID, LTRIM(RTRIM(D.EMPID))
                                                ORDER BY ISNULL(D.UPDATE_DATE, D.REC_DATE) DESC) AS RN
                        FROM dbo.GIFT_HR_EVENT_DETAIL D
                        INNER JOIN E ON E.ID = D.EVENT_ID
                        WHERE D.DELETE_DATE IS NULL
                    ),
                    P AS (
                        SELECT T.EVENT_ID, T.EMP_ID AS EMPID
                        FROM dbo.GIFT_HR_EVENT_TARGET T
                        INNER JOIN E ON E.ID = T.EVENT_ID
                        UNION
                        SELECT EVENT_ID, EMPID FROM D WHERE RN = 1
                    )
                    SELECT
                        P.EVENT_ID,
                        E.EVENT_NAME,
                        P.EMPID,
                        EI.EMP_NAME,
                        HD.DEPT_NAME,
                        COALESCE(NULLIF(D.SHIFT_NEW, ''), T.SHIFT_NAME, UPPER(LTRIM(RTRIM(HS.SHIFT_NAME)))) AS SHIFT_NEW,
                        CASE WHEN D.EMPID IS NULL THEN 0
                            WHEN D.STATUS_GIFT = 2 THEN 2
                            ELSE 1 END AS STATUS_GIFT,
                        CASE WHEN D.STATUS_GIFT = 2 THEN ISNULL(D.UPDATE_DATE, D.REC_DATE) END AS RECEIVED_AT
                    FROM P
                    INNER JOIN E ON E.ID = P.EVENT_ID
                    LEFT JOIN dbo.GIFT_HR_EVENT_TARGET T ON T.EVENT_ID = P.EVENT_ID AND T.EMP_ID = P.EMPID
                    LEFT JOIN D ON D.EVENT_ID = P.EVENT_ID AND D.EMPID = P.EMPID AND D.RN = 1
                    LEFT JOIN dbo.HR_HBD_EMPLOYEE_INFO EI ON EI.EMP_ID = P.EMPID
                    LEFT JOIN [ITDB].[dbo].[HR_HBD_DEPT] HD ON HD.ID = EI.DEPT
                    LEFT JOIN [ITDB].[dbo].[HR_HBD_SHIFT] HS ON HS.ID = EI.EMP_SHIFT
                    ORDER BY P.EVENT_ID, P.EMPID;";
        }
    }

}