using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.DirectoryServices;
using YTMT_GIFT.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace YTMT_GIFT.Component
{
    public class EmployeeBuilder
    {
        public static async Task<List<EmployeeModel>> fetchEmpBuilder(int active, IConfiguration configuration)
        {
            // Implement your SQL authentication logic here if needed
            var result = await new EmployeeData().__fetchEmpData(active, configuration);
            return result;
        }
       
    }

    public class EmployeeData
    {
        public async Task<List<EmployeeModel>> __fetchEmpData(
            int active,
            IConfiguration configuration
        )
        {
            var sqlHelper = new Connection(configuration);
            string sqlstr = EmployeeStrSQL.__fetehEmployeeChkSQL();

            var parameters = new Dictionary<string, object?>
            {
                { "@active", active }
            };

            List<EmployeeModel> lst = await sqlHelper.ExecuteListAsync(
                    sqlText: sqlstr,
                    parameters: parameters,
                    timeoutSeconds: 10,
                    mapRow: dr => new EmployeeModel
                    {
                        ID = int.TryParse(sqlHelper.DataCols(dr, "ID"), out var id) ? id : (int?)null,
                        EMP_ID = sqlHelper.DataCols(dr, "EMP_ID"),
                        EMP_NAME = sqlHelper.DataCols(dr, "EMP_NAME"),
                        EMP_MONTH = sqlHelper.DataCols(dr, "EMP_MONTH"),
                        DEPT = sqlHelper.DataCols(dr, "DEPT"),
                        SECTION = sqlHelper.DataCols(dr, "SECTION"),
                        PLANT = sqlHelper.DataCols(dr, "PLANT"),
                        EMP_SHIFT = sqlHelper.DataCols(dr, "EMP_SHIFT"),
                        RESIGN = bool.TryParse(sqlHelper.DataCols(dr, "RESIGN"), out var resign) && resign,
                        REC_BY = sqlHelper.DataCols(dr, "REC_BY"),
                        DEPT_NAME = sqlHelper.DataCols(dr, "DEPT_NAME"),
                        PLANT_NAME = sqlHelper.DataCols(dr, "PLANT_NAME"),
                        SHIFT_NAME = sqlHelper.DataCols(dr, "SHIFT_NAME"),
                        REC_DATE = sqlHelper.DataCols(dr, "REC_DATE"),
                        MODIFY_BY = sqlHelper.DataCols(dr, "MODIFY_BY"),
                        MODIFY_DATE = sqlHelper.DataCols(dr, "MODIFY_DATE"),
                    });
                return lst;
        }

       
        
    }

    public class EmployeeStrSQL
    {
        public static string __fetehEmployeeChkSQL()
        {
            return $@"SELECT E.[ID]
                            ,E.[EMP_ID]
                            ,E.[EMP_NAME]
                            ,E.[EMP_MONTH]
                            ,E.[DEPT]
                            ,D.DEPT_NAME
                            ,E.[SECTION]
                            ,E.[PLANT]
                            ,P.PLANT_NAME
                            ,E.[EMP_SHIFT]
                            ,S.SHIFT_NAME
                            ,E.[RESIGN]
                            ,E.[REC_BY]
                            ,E.[REC_DATE]
                            ,E.[MODIFY_BY]
                            ,E.[MODIFY_DATE]
                        FROM [ITDB].[dbo].[HR_HBD_EMPLOYEE_INFO] AS E
                        LEFT JOIN [ITDB].[dbo].[HR_HBD_DEPT] AS D ON D.ID = E.DEPT AND D.FLAG = 0
                        LEFT JOIN [ITDB].[dbo].[HR_HBD_SHIFT] AS S ON S.ID = E.EMP_SHIFT AND S.FLAG = 0
                        LEFT JOIN [ITDB].[dbo].[HR_HBD_PLANT] AS P ON P.ID = E.PLANT AND P.FLAG = 0
                        WHERE E.[RESIGN] = @active 
                        ORDER BY E.[EMP_ID];";
        }

        public string strSqlSelectEmployeeForCloud()
        {
            return @"
                SELECT  E.EMP_ID      AS EmployeeId,
                        E.EMP_NAME    AS Name,
                        S.SHIFT_NAME  AS Shift,
                        E.PLANT       AS Plant,
                        D.DEPT_NAME   AS Dept,
                        CASE WHEN E.RESIGN = 1 THEN 'RESIGNED' ELSE 'ACTIVE' END AS Status
                FROM    [ITDB].[dbo].[EMPLOYEE] E
                LEFT JOIN [ITDB].[dbo].[DEPARTMENT] D ON D.DEPT_ID  = E.DEPT_ID
                LEFT JOIN [ITDB].[dbo].[SHIFT]      S ON S.SHIFT_ID = E.SHIFT_ID
            ";
        }
    }
}