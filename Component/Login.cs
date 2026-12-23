using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.DirectoryServices;
using System.Net;                        // HttpStatusCode
using System.Net.Http.Json;              // PostAsJsonAsync
using System.Text.Json.Serialization;    // JsonPropertyName
using YTMT_GIFT.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace YTMT_GIFT.Component
{
    public class LoginBuilder
    {
        public static async Task<List<LoginModel>> GetSqlAuthBuild(string users, IConfiguration configuration)
        {
            // Implement your SQL authentication logic here if needed
            var result = await new LoginData().__fetchSqlAuthData(users, configuration);
            return result;
        }
        public static async Task<List<LoginModel>> GetADLoginBuild(string users, string password, int? roles, HttpContext httpContext, Member mem, ProductModel context)
        {
            var result = await new LoginData().GetADLoginData(users, password, httpContext, mem, context, roles);
                        //  await new LoginData().LogsUsersAD(users,"Login AD",$"User with username {users.Trim()} logged in.", configuration);
            return result;
        } 

        public static async Task<SyncStaffResult> SyncStaffToCloudBuilder(IConfiguration configuration, IHttpClientFactory _httpFactory)
                            => await new LoginData().SyncStaffToCloud(configuration, _httpFactory);

    }

    public class LoginData
    {

        private List<MemberDB> MemList = new List<MemberDB>();
        private string Result = "", qDB = "";
        private string LdPath = "LDAP://10.102.1.21", // LDAP Path for Active Directory
                Username = "", Pass = "", adUserID = "", adName = "", adMail = "", adPhone = "";
        public int LoginCnt = 1;
        private string btnLogin = "<button type=\"button\" class=\"btn btn-warning\" onclick=\"LoginForm();\"> Click here to <i class=\"fa fa-reply\"></i> login again.</button>";


        public async Task<List<LoginModel>> __fetchSqlAuthData(
            string users,IConfiguration configuration
        )
        {
            var sqlHelper = new Connection(configuration);
            string sqlstr = LoginStrSQL.__fetehLoginChkSQL();

            var param = new Dictionary<string, object?>
            {
                { "@p1", users.Trim() }
            };

            List<LoginModel> lst = await sqlHelper.ExecuteListAsync(
                    sqlText: sqlstr,
                    parameters: param,
                    timeoutSeconds: 10,
                    mapRow: dr => new LoginModel
                    {
                        ID = int.TryParse(sqlHelper.DataCols(dr, "ID"), out var id) ? id : (int?)null,
                        BLD_NM = sqlHelper.DataCols(dr, "USERNAME"),
                        DEPT = sqlHelper.DataCols(dr, "DEPT"),
                        PLANT = sqlHelper.DataCols(dr, "PLANT"),
                        BLD_EMP_ID = sqlHelper.DataCols(dr, "USERID"),
                        PLAN_NAME = sqlHelper.DataCols(dr, "PLAN_NAME"),
                        ROLES = int.TryParse(sqlHelper.DataCols(dr, "EMP_ROLE"), out var roles) ? roles : (int?)null,
                    });
                return lst;
        }

        public async Task<List<LoginModel>> GetADLoginData(
            string users,
            string password,
            HttpContext httpContext,
            Member Mem,
            ProductModel db,
            int? roles)
        {
            Mem.db = db;
            var resultList = new List<LoginModel>();
            var usernameClean = (users ?? "").Trim();
            var loginAttempt = 1;

            while (loginAttempt <= 2)
            {
                var ldapPath = await Mem.AdUserIP(loginAttempt.ToString());

                try
                {
                    var adUser = AuthenticateAndFetchAdUser(ldapPath, usernameClean, password);
                    if (adUser == null)
                    {
                        Result = $"Can't find user {usernameClean}!!!<br />{btnLogin}";
                        return resultList;
                    }

                    var memberInfo = (await Mem.GetUserInfo(usernameClean.ToUpper()))?.FirstOrDefault();
                    if (memberInfo == null ||
                        !string.Equals(adUser.UserId, memberInfo.USERNAME, StringComparison.OrdinalIgnoreCase))
                    {
                        Result = $"NG|{adUser.UserId.ToUpper()}|{adUser.Mail}|{adUser.Name}|";
                        return resultList;
                    }

                    // บันทึก Session, Cookie และประวัติการ Login
                    SaveSessionData(httpContext, memberInfo, adUser);
                    CookieRecord(
                        memberInfo.ID.ToString() ?? "",
                        adUser.UserId.ToUpper(),
                        "",
                        memberInfo.NAME ?? "",
                        memberInfo.E_MAIL ?? "",
                        memberInfo.STAFF_GROUP ?? "",
                        memberInfo.DEPT ?? "",
                        memberInfo.DEPT_NAME ?? "",
                        adUser.Phone,
                        memberInfo.PLANT ?? "",
                        memberInfo.PLANT_NAME ?? "",
                        roles,
                        httpContext);

                    await Mem.LogonRecord(memberInfo.ID.ToString() ?? "");

                    resultList.Add(BuildLoginModel(memberInfo, adUser));
                    Result = "success";
                    return resultList;
                }
                catch (Exception ex)
                {
                    if (loginAttempt == 1)
                    {
                        loginAttempt = 2;
                        continue; // ลอง LDAP สำรอง
                    }

                    throw new Exception($"Step Error (LdPath={ldapPath}): {ex.Message}", ex);
                }
            }

            return resultList;
        }

        private AdUserInfo? AuthenticateAndFetchAdUser(string ldapPath, string username, string password)
        {
            using var entry = new DirectoryEntry(ldapPath, username, password);
            using var searcher = new DirectorySearcher(entry)
            {
                Filter = $"(anr={EscapeLdapFilter(username)})",
                Sort = new SortOption("Mail", SortDirection.Ascending)
            };

            var result = searcher.FindOne();
            var de = result?.GetDirectoryEntry();
            var samAccountName = de?.Properties["sAMAccountName"]?.Value?.ToString();

            if (string.IsNullOrWhiteSpace(samAccountName))
            {
                return null;
            }

            return new AdUserInfo
            {
                UserId = samAccountName,
                Name = de?.Properties["Name"]?.Value?.ToString() ?? "",
                Mail = de?.Properties["Mail"]?.Value?.ToString() ?? "",
                Phone = de?.Properties["telephoneNumber"]?.Value?.ToString() ?? ""
            };
        }

        private void SaveSessionData(HttpContext httpContext, MemberDB member, AdUserInfo adUser)
        {
            var userId = member.ID.ToString() ?? "";
            var empNo = adUser.UserId.ToUpper();

            httpContext.Session.SetString("PRO_USER_ID", userId);
            httpContext.Session.SetString("HR_USERNAME", empNo);
            httpContext.Session.SetString("HR_EMP_ID", empNo);
            httpContext.Session.SetString("PRO_USERNAME", empNo);
            httpContext.Session.SetString("PRO_NAME", member.NAME ?? "");
            httpContext.Session.SetString("PRO_MAIL", adUser.Mail);
            httpContext.Session.SetString("IT_DEV_PHONE", adUser.Phone);
            httpContext.Session.SetString("PRO_GROUP", member.STAFF_GROUP ?? "");
            httpContext.Session.SetString("PRO_DEPT", member.DEPT ?? "");
            httpContext.Session.SetString("PRO_DEPT_NAME", member.DEPT_NAME ?? "");
            httpContext.Session.SetString("PLANT", member.PLANT ?? "");
            httpContext.Session.SetString("PLAN_NAME", member.PLANT_NAME ?? "");
        }

        private LoginModel BuildLoginModel(MemberDB member, AdUserInfo adUser)
        {
            var empNo = adUser.UserId.ToUpper();
            int.TryParse(member.ID.ToString(), out var parsedId);
            int.TryParse(member.STAFF_GROUP, out var groupId);

            return new LoginModel
            {
                ID = parsedId > 0 ? parsedId : null,
                BLD_EMP_NO = empNo,
                BLD_EMP_ID = empNo,
                BLD_NM = member.NAME ?? "",
                DEPT = member.DEPT ?? "",
                PLANT = member.PLANT ?? "",
                PLAN_NAME = member.PLANT_NAME ?? "",
                GROUP_ID = groupId,
                EXPIRE_DATE = null,
                EXPIRE_DATE_UP = null,
                EXPIRE_SEND = null,
                EXPIRE_DATE_SEND = null
            };
        }

        private string EscapeLdapFilter(string input) =>
            input.Replace("\\", "\\5c")
                .Replace("*", "\\2a")
                .Replace("(", "\\28")
                .Replace(")", "\\29")
                .Replace("\0", "\\00");

        public void CookieRecord(string ID, string ytmtID, string Pass, string Name, string Mail, string Group, string Dept, string DeptName, string Phone, string Plant, string PlantName, int? roles, HttpContext httpContext)
        {
            var cookieOptions = new CookieOptions
            {
                Expires = DateTime.Now.AddHours(8),
                HttpOnly = false,
                Path = "/",
                IsEssential = true // 
            };

            httpContext.Response.Cookies.Append("PRO_USER_ID", ID, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_USERNAME", ytmtID, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_NAME", Name, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_MAIL", Mail, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_GROUP", Group, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_DEPT", Dept, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_DEPT_NAME", DeptName, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_PHONE", Phone, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_PLANT", Plant, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_PLANT_NAME", PlantName, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_PASS", Pass, cookieOptions);
            httpContext.Response.Cookies.Append("PRO_ROLES", roles?.ToString() ?? "", cookieOptions);
            
            httpContext.Response.Cookies.Append("HR_ROLE", roles?.ToString() ?? "", cookieOptions);
            httpContext.Response.Cookies.Append("HR_USERNAME", ytmtID, cookieOptions);
            httpContext.Response.Cookies.Append("HR_EMP_ID", ytmtID, cookieOptions);

            httpContext.Session.SetString("ID", ID ?? "");
            httpContext.Session.SetString("EMP_NO", ytmtID.ToUpper());
            httpContext.Session.SetString("EMP_NAME", Name ?? "");
            httpContext.Session.SetString("PRO_MAIL", Mail ?? "");
            httpContext.Session.SetString("IT_DEV_PHONE", Phone ?? "");
            httpContext.Session.SetString("GROUP_ID", Group ?? "");
            httpContext.Session.SetString("DEPT", Dept ?? "");
            httpContext.Session.SetString("PRO_DEPT_NAME", DeptName ?? "");
            httpContext.Session.SetString("PLANT", Plant ?? "");
            httpContext.Session.SetString("PLAN_NAME", PlantName ?? "");
            httpContext.Session.SetString("ROLES", roles?.ToString() ?? "");
            httpContext.Session.SetString("HR_ROLE", roles?.ToString() ?? "");
            httpContext.Session.SetString("HR_USERNAME", ytmtID ?? "");
            httpContext.Session.SetString("HR_EMP_ID", ytmtID ?? "");
        }
        

        public async Task<SyncStaffResult> SyncStaffToCloud(IConfiguration configuration, IHttpClientFactory _httpFactory)
        {
            var result = new SyncStaffResult();
            var strSql = new LoginStrSQL();

            var master = await MasterConfig.LoadAsync(configuration);
            string apiUrl = master.Get("CLOUD_API_BASE_URL_STAFF")?.TrimEnd('/')
                ?? throw new Exception("ไม่พบค่า CLOUD_API_BASE_URL_STAFF ในตาราง Master");

            var sqlHelper = new Connection(configuration);
            DataTable dt = await sqlHelper.QueryTable(strSql.strSqlFetchStaffForSync(), new List<SqlParameter>());

            // รวมตาม email: ถ้ามีแถวไหนยังใช้งาน (FLAG=1) ถือว่ายังใช้งาน
            var staffs = dt.AsEnumerable()
                .GroupBy(r => r["EMAIL"].ToString()!)
                .Select(g => new
                {
                    Email  = g.Key,
                    Name   = g.OrderByDescending(r => Convert.ToInt32(r["FLAG"])).First()["NAME"]?.ToString() ?? "",
                    Active = g.Any(r => Convert.ToInt32(r["FLAG"]) == 1)
                }).ToList();

            result.Total = staffs.Count;
            var client = _httpFactory.CreateClient("CloudApi");

            foreach (var s in staffs)
            {
                try
                {
                    if (s.Active)
                    {
                        var body = new CloudStaffModel { Email = s.Email, Name = s.Name, Enabled = true };
                        var (status, resp) = await PostOne(client, apiUrl, body);
                        if (status == HttpStatusCode.Conflict)                 // 409 → ลองใหม่ 1 ครั้ง
                            (status, resp) = await PostOne(client, apiUrl, body);

                        if (status == HttpStatusCode.Created) result.Created++;
                        else if (status == HttpStatusCode.NoContent || status == HttpStatusCode.OK) result.Updated++;
                        else Fail(result, s.Email, status, resp);
                    }
                    else
                    {
                        var (status, resp) = await DeleteOne(client, apiUrl, s.Email);
                        if (status == HttpStatusCode.OK || status == HttpStatusCode.NoContent || status == HttpStatusCode.NotFound)
                            result.Deleted++;
                        else Fail(result, s.Email, status, resp);
                    }
                }
                catch (Exception ex)
                {
                    result.Failed++;
                    result.Errors.Add($"{s.Email}: {ex.Message}");
                }
            }
            return result;
        }

        private static async Task<(HttpStatusCode Status, string Body)> PostOne(HttpClient client, string apiUrl, CloudStaffModel staff)
        {
            using var res = await client.PostAsJsonAsync(apiUrl, staff);
            return (res.StatusCode, await res.Content.ReadAsStringAsync());
        }

        private static async Task<(HttpStatusCode Status, string Body)> DeleteOne(HttpClient client, string apiUrl, string email)
        {
            using var res = await client.DeleteAsync($"{apiUrl}/{Uri.EscapeDataString(email)}");
            return (res.StatusCode, await res.Content.ReadAsStringAsync());
        }

        private static void Fail(SyncStaffResult r, string email, HttpStatusCode status, string body)
        {
            r.Failed++;
            r.Errors.Add($"{email}: {(int)status} {body}");
        }
    }

    public class LoginStrSQL
    {
        public static string __fetehLoginChkSQL()
        {
            return $@"SELECT [ID]
                            ,[EMP_ID]
                            ,[PASSWORD]
                            ,[EMP_NAME]
                            ,[EMP_MAIL]
                            ,[EMP_ROLE]
                            ,[REC_BY]
                            ,[REC_DATE]
                            ,[FLAG]
                            ,[DEPT_ID]
                            ,[SECT_ID]
                        FROM [ITDB].[dbo].[HR_HBD_LOGIN]
                        WHERE FLAG = 1 AND EMP_ID = @p1;";
        }

        // TODO: เปลี่ยนชื่อคอลัมน์ให้ตรงกับ HR_HBD_LOGIN จริง
        public string strSqlFetchStaffForSync()
        {
            return @"
                SELECT
                    LOWER(LTRIM(RTRIM(L.EMP_MAIL)))  AS EMAIL,
                    LTRIM(RTRIM(L.EMP_NAME))         AS NAME,
                    ISNULL(L.FLAG, 0)                AS FLAG
                FROM [ITDB].[dbo].[HR_HBD_LOGIN] L
                WHERE L.EMP_MAIL IS NOT NULL
                AND LTRIM(RTRIM(L.EMP_MAIL)) <> '';";
        }
    }
}