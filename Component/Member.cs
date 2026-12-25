using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Data.SqlClient;
using System.ComponentModel.DataAnnotations;
using YTMT_GIFT.Models;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace YTMT_GIFT.Component
{
    public class Member
    {
        private readonly IConfiguration? _configuration;
        // private readonly SQLServer? Sql;

        private readonly ControlAll? control;
        private readonly MemberStm? Stm;
        private readonly MemberData? data;
        private readonly FormHtml? form;
        public ProductModel? db;

        public Member(IConfiguration configuration)
        {
            _configuration = configuration;

            control = new ControlAll();
            form = new FormHtml();
            Stm = new MemberStm();
            data = new MemberData(_configuration);
        }

        List<MemberDB> mList;

        string Perform = "0", qDB = "", button = "";
        int idEdit = 0;

        public async Task<int> Permission(string permis, string group) // แสดงความสามารถออกมาเป็นตัวเลข
        {
            int permisNo = 0;
            Stm.GROUP_NAME = group;
            Stm.PERMIS_NAME = permis;

            string qDB = Stm.PermisControl();

            // ใส่ await เพื่อดึง List<MemberUser> ออกมาจาก Task
            List<MemberDB> mList = await data.MemberTable(qDB);

            foreach (var item in mList)
            {
                permisNo = control.conToInt(item.PERFORM);
            }

            return permisNo;
        }

        public async Task<bool> PermisssionCheck(string permis, string group) // แสดงความสามารถออกมาเป็นตัวเลข
        {
            bool per = false;

            Stm.GROUP_NAME = group;
            Stm.PERMIS_NAME = permis;

            string qDB = Stm.PermisControl();

            // ใส่ await เพื่อดึง List<MemberUser> ออกมาจาก Task
             mList = await data.MemberTable(qDB);

            foreach (var item in mList)
            {
                if (control.conToInt(item.PERFORM) > 0) { per = true; }
                else { per = false; }
            }

            return per;
        }

        public async Task<string> PermisssionShow(string permis, string group) // แสดงความสามารถออกมาเป็นตัวเลข
        {
            string? Perform = "";
            Stm.GROUP_NAME = group;
            Stm.PERMIS_NAME = permis;

            string qDB = Stm.PermisControl();

            // ใส่ await เพื่อดึง List<MemberUser> ออกมาจาก Task

            if (permis == "0") { Perform = "3"; }
            else
            {
                if (group == "" || group == null) { Perform = "0"; }
                else
                {
                    mList = await data.MemberTable(qDB);
                    foreach (var item in mList) { Perform = item.PERFORM; }
                }
            }
            return Perform;
        }


        // ควบคุมปุ่มจากสิทธิ์
        public async Task<string> PermisBtn(string permis, string group, string btn, string id, string html, string icon, string val)
        {
            int permisNo = await Permission(permis, group); button = "";
            switch (btn)
            {
                case "view":
                    if (permisNo > 0) { button = form.Button(id, "btn btn-default", html, icon, val); }
                    break;
                case "Add":
                case "Edit":
                    if (permisNo >= 2) { button = form.Button("btnSave", "btn btn-default", html, icon, val); }
                    break;
                case "Delete":
                    if (permisNo > 2) { button = form.Button(id, "btn btn-default", html, icon, val); }
                    break;
            }
            return button;
        }

        public string MsgPermis = "<div class=\"alert alert-danger\" style=\"min-height: 70vh;\"><h1>Do not have permission to this page!</h1>" +
            "<button type=\"button\" class=\"btn btn-default\" onclick=\"Login();\"><i class=\"fa fa-sign-in\"></i> Click here to login</button>" +
            "</div>";
        public string btnPermis = "<button type=\"button\" class=\"btn btn-default\" onclick=\"Login();\"><i class=\"fa fa-sign-in\"></i> Please click here to login</button>";


        public async Task<String> GetNameByID(String id)
        {
            String name = "";
            Stm.ID = id; qDB = Stm.UserViewByID();
            mList = await data.MemberTable(qDB);
            foreach (var item in mList) { name = item.NAME; }
            return name;
        }

        public async Task<String> GetUserNameByID(String id)
        {
            String name = "";
            Stm.ID = id; qDB = Stm.UserViewByID();
            mList = await data.MemberTable(qDB);
            foreach (var item in mList) { name = item.USERNAME; }
            return name;
        }

        public async Task<List<MemberDB>> GetUserInfo(String Username)
        {
            Stm.USERNAME = Username.ToUpper(); qDB = Stm.UserViewByUsername();
            mList = await data.MemberTable(qDB);
            return mList;
        }

        public async Task<String> GetDeptNameByID(String id)
        {
            String name = "";
            Stm.ID = id; qDB = Stm.GetDeptNameByID();
            mList = await data.MemberTable(qDB);
            foreach (var item in mList) { name = item.DEPT; }
            return name;
        }

        public async Task<string> AdUserIP(String id)
        {
            string ldap = "LDAP://10.102.1.21";
            try
            {
                mList = await data.MemberTable(Stm.AdUserIP(id));
                // เช็กก่อนว่ามีข้อมูล และคอลัมน์ LDAP_PATH ไม่ใช่ค่าว่าง ถึงจะเอามาใช้
                if (mList != null && mList.Count > 0 && !string.IsNullOrWhiteSpace(mList[0].LDAP_PATH))
                {
                    ldap = mList[0].LDAP_PATH;
                }
            }
            catch (Exception) { }
            return ldap;
        }

        public async Task LogonRecord(string UserID)
        {
             

            try
            {
                idEdit = control.conToInt(UserID);
                var M = db.PRO_REPORT_STAFF_USER.FirstOrDefault(x => x.ID == idEdit && x.DEL_STATE >= 0);
                if (M != null)
                {
                    M.LOGON_DATE = DateTime.Now;
                    M.LOGON_CNT = M.LOGON_CNT + 1;
                    await db.SaveChangesAsync();
                }
            }
            catch (Exception) { }
        }

        public async Task<string> MemberRecord(MemberGet MemGet, string RecBy)
        {
            string GroupUser = "";
            try
            {
                if (MemGet.txtGroup == "" || MemGet.txtGroup == null)
                {
                    qDB = Stm.DepartmentViewByID(MemGet.txtDept);
                    mList = await data.MemberTable(qDB);
                    GroupUser = mList[0].GROUP_ID;
                }
            }
            catch (Exception) { }
            try
            {
                idEdit = control.conToInt(MemGet.txtID);
                if (idEdit > 0)
                {
                    // แก้ไขข้อมูล
                    var user = db.PRO_REPORT_STAFF_USER.FirstOrDefault(x => x.ID == idEdit && x.DEL_STATE >= 0);
                    if (user == null)
                        return "ไม่พบข้อมูล !";
                    user.USERNAME = MemGet.txtUser?.Trim();
                    user.PASSWORD = MemGet.txtPassword;
                    user.NAME = MemGet.txtName;
                    user.E_MAIL = MemGet.txtMail;
                    user.DEPT = control.conToInt(MemGet.txtDept);
                    user.STAFF_GROUP = control.conToInt(GroupUser);
                    user.MODIFY_BY = control.conToInt(RecBy);
                    user.MODIFY_DATE = DateTime.Now;
                    await db.SaveChangesAsync();
                    return "OK";
                }
                else
                {
                    // เพิ่มข้อมูลใหม่
                    string username = MemGet.txtUser?.Trim();
                    var exist = db.PRO_REPORT_STAFF_USER.FirstOrDefault(x => x.USERNAME == username && x.DEL_STATE >= 0);
                    if (exist != null)
                        return MemGet.txtUser + " already! (มีแล้ว !)";
                    var user = new PRO_REPORT_STAFF_USER
                    {
                        USERNAME = MemGet.txtUser?.Trim(),
                        PASSWORD = MemGet.txtPassword,
                        NAME = MemGet.txtName,
                        E_MAIL = MemGet.txtMail,
                        DEPT = control.conToInt(MemGet.txtDept),
                        STAFF_GROUP = control.conToInt(GroupUser),
                        REC_BY = control.conToInt(RecBy),
                        REC_DATE = DateTime.Now,
                        DEL_STATE = 0,
                        LOGON_CNT = 0
                    };
                    db.PRO_REPORT_STAFF_USER.Add(user);
                    await db.SaveChangesAsync();
                    return "OK";
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

    }

    public class MemberUser
    {
        public int? ID { get; set; }
        public string? USERNAME { get; set; }
        public string? PASSWORD { get; set; }
        public string? NAME { get; set; } public string? E_MAIL { get; set; } public string? DEPT { get; set; }
        public string? STAFF_GROUP { get; set; } public string? GROUP_NAME { get; set; }
        public string? DETAIL { get; set; } public string? DEPT_NAME { get; set; }

        public string? PERMIS_NAME { get; set; } public string? PERFORM { get; set; }

        public string? REC_BY { get; set; } public string? REC_DATE { get; set; }
        public string? MODIFY_BY { get; set; } public string? MODIFY_DATE { get; set; }
        public string? LOGON_DATE { get; set; }
        public string? LDAP_PATH { get; set; }

        public string? YTMT_ID { get; set; } public string? STATUS_DEL { get; set; }
        public virtual ICollection<MemberUser>? MemberUsers { get; set; }
    }

    public class MemberData
    {

        private readonly IConfiguration? _configuration;
        private readonly Connection? Sql;

        public MemberData(IConfiguration configuration)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            Sql = new Connection(_configuration);
        }


        //SQLServs Sql = new SQLServs();
        ControlAll control = new ControlAll();

        public async Task<List<MemberDB>> MemberTable(string qDB)
        {
            //Sql.SQLConnectionOpen();// เปิด Connection
            string conn = _configuration?.GetConnectionString("dbConnect")
            ?? throw new InvalidOperationException("Connection string 'dbConnect' not found.");


            List<MemberDB> mList = new List<MemberDB>();

            using (var con = new SqlConnection(conn))
            {
                await con.OpenAsync();

                using (var sqlcmd = new SqlCommand(qDB, con))
                {
                    using (var dr = await sqlcmd.ExecuteReaderAsync())
                    {
                        if (dr.HasRows)
                        {
                            while (await dr.ReadAsync())
                            {
                                var M = new MemberDB
                                {

                                    ID = Sql.DataCols(dr, "ID"),
                                    USERNAME = Sql.DataCols(dr, "EMP_ID"),
                                    // PASSWORD = Sql.DataCols(dr, "PASSWORD"),
                                    NAME = Sql.DataCols(dr, "EMP_NAME"),
                                    E_MAIL = Sql.DataCols(dr, "EMP_MAIL"),
                                    DEPT = Sql.DataCols(dr, "DEPT_ID"),
                                    STAFF_GROUP = Sql.DataCols(dr, "EMP_ROLE"),
                                    GROUP_NAME = Sql.DataCols(dr, "ROLE_NAME"),
                                    // GROUP_ID = Sql.DataCols(dr, "EMP_ROLE"),
                                    // DETAIL = Sql.DataCols(dr, "DETAIL"),
                                    DEPT_NAME = Sql.DataCols(dr, "DEPT_NAME"),
                                    // PERMIS_NAME = Sql.DataCols(dr, "PERMIS_NAME"),
                                    // PERFORM = Sql.DataCols(dr, "PERFORM"),
                                    REC_BY = Sql.DataCols(dr, "REC_BY"),
                                    REC_DATE = Sql.DataCols(dr, "REC_DATE"),
                                    // MODIFY_BY = Sql.DataCols(dr, "MODIFY_BY"),
                                    // MODIFY_DATE = Sql.DataCols(dr, "MODIFY_DATE"),
                                    // LOGON_DATE = Sql.DataCols(dr, "LOGON_DATE"),
                                    // PLANT = Sql.DataCols(dr, "PLANT"),
                                    // PLANT_NAME = Sql.DataCols(dr, "PLANT_NAME"),

                                    //YTMT_ID = Sql.DataCols(dr, "YTMT_ID"),
                                    //STATUS_DEL = Sql.DataCols(dr, "STATUS_DEL")
                                }
                            ;
                                mList.Add(M);
                            }
                            mList.TrimExcess();
                        }
                    }
                }
                await con.CloseAsync();
            }
            return mList;
        }

    }


    public class MemberStm
    {
        public string? ID, USERNAME, PASSWORD, NAME, STAFF_GROUP, REC_BY, REC_DATE, MODIFY_BY, MODIFY_DATE, E_MAIL, DEPT,
            GROUP_NAME, PERMIS_NAME, PERFORM;

        public string GetUsersByID(int id)
        {
            return @"SELECT [ID]
                      ,[USERNAME]
                      ,[PASSWORD]
                      ,[NAME]
                      ,[E_MAIL]
                      ,[DEPT]
                      ,[STAFF_GROUP]
                      ,[REC_BY]
                      ,[REC_DATE]
                      ,[MODIFY_BY]
                      ,[MODIFY_DATE]
                      ,[DEL_STATE]
                      ,[LOGON_DATE]
                      ,[LOGON_CNT]
                  FROM [PRODUCTION].[dbo].[PRO_REPORT_STAFF_USER] 
                    WHERE ID = " + id + " AND [DEL_STATE] = 0";
        }

        public string AdUserIP(string idAd)
        {
            return "SELECT * FROM AD_USER_IP WHERE ID = " + idAd;
        }

        // public string UserViewByUsername()
        // {
        //     return @"SELECT T1.ID, T1.USERNAME, T1.PASSWORD, T1.NAME, T1.E_MAIL, T1.DEPT, T1.STAFF_GROUP, T1.REC_BY, T1.REC_DATE, T1.MODIFY_BY, T1.MODIFY_DATE, T1.DEL_STATE, T1.LOGON_DATE,
        //                 T2.GROUP_NAME, T3.DEPT DEPT_NAME 
        //             FROM PRO_REPORT_STAFF_USER T1 
        //                     LEFT JOIN PRO_REPORT_STAFF_GROUP T2 ON T2.ID=T1.STAFF_GROUP 
        //                     LEFT JOIN PRO_REPORT_DEPT T3 ON T3.ID=T1.DEPT 
        //             WHERE T1.DEL_STATE >= 0 AND T1.USERNAME = '" + USERNAME + "' ";
        // }
        public string UserViewByUsername()
        {
            // return @"SELECT T1.ID, T1.USERNAME, 
            //                 T1.PASSWORD, 
            //                 T1.NAME, 
            //                 T1.E_MAIL, 
            //                 T1.DEPT, 
            //                 T1.STAFF_GROUP,
            //                 T1.REC_BY,
            //                 T1.REC_DATE,
            //                 T1.MODIFY_BY, 
            //                 T1.MODIFY_DATE,
            //                 T1.DEL_STATE, 
            //                 T1.LOGON_DATE,
            //                 ('0000'+ CONVERT(NVARCHAR, E1.PLANT)) AS PLANT,
            //                 E2.PLANT_NAME,
            //                 T2.GROUP_NAME, 
            //                 T3.DEPT DEPT_NAME 
            //             FROM PRODUCTION.[dbo].PRO_REPORT_STAFF_USER T1 
            //             LEFT JOIN PRODUCTION.[dbo].PRO_REPORT_STAFF_GROUP T2 ON T2.ID=T1.STAFF_GROUP 
            //             LEFT JOIN PRODUCTION.[dbo].PRO_REPORT_DEPT T3 ON T3.ID=T1.DEPT 
            //             LEFT JOIN [ITDB].[dbo].[HR_HBD_EMPLOYEE_INFO] E1 ON E1.EMP_ID = T1.USERNAME
            //             LEFT JOIN [ITDB].[dbo].[HR_HBD_PLANT] E2 ON E2.ID = CONVERT(INT, E1.PLANT)
            //         WHERE T1.DEL_STATE >= 0 AND T1.USERNAME = '" + USERNAME + "' ";

            return $@"SELECT T1.ID, 
                        T1.EMP_ID, 
                        T1.EMP_NAME, 
                        T1.EMP_MAIL, 
                        T1.DEPT_ID, 
                        HD.DEPT_NAME,
                        HR.ROLE_NAME,
                        T1.EMP_ROLE
                    FROM HR_HBD_LOGIN AS T1
                    LEFT JOIN HR_HBD_DEPT AS HD ON HD.ID = T1.DEPT_ID
                    LEFT JOIN HR_HBD_ROLE AS HR ON HR.ID = T1.EMP_ROLE
                WHERE T1.FLAG = 1 AND T1.EMP_ID = '" + USERNAME + "'";
        }

        public string UserViewByUserAlready()
        {
            return "SELECT * FROM PRO_REPORT_STAFF_USER WHERE USERNAME = '" + USERNAME + "' AND DEL_STATE > -1";
        }

        public string UserViewByID()
        {
            return "SELECT * FROM PRO_REPORT_STAFF_USER WHERE ID = " + ID + " ";
        }

        public string UserView()
        {
            return @"SELECT * FROM PRO_REPORT_STAFF_USER WHERE DEL_STATE > -1 ";
        }

        public string UserViewAll()
        {
            if (STAFF_GROUP == "" || STAFF_GROUP == null) { STAFF_GROUP = ""; }
            else { STAFF_GROUP = " AND T1.STAFF_GROUP = " + STAFF_GROUP + " "; }
            if (DEPT == "" || DEPT == null) { DEPT = ""; }
            else { DEPT = " AND T1.DEPT = " + DEPT + " "; }
            return @"SELECT T1.ID, T1.USERNAME, T1.E_MAIL, T1.NAME, T1.STAFF_GROUP, T1.REC_BY, CONVERT(CHAR(19),T1.REC_DATE,120) REC_DATE, 
                            T2.GROUP_NAME, T3.DEPT, CONVERT(CHAR(19),T1.LOGON_DATE,120) LOGON_DATE  
                        FROM PRO_REPORT_STAFF_USER T1 
                            LEFT JOIN PRO_REPORT_STAFF_GROUP T2 ON T2.ID=T1.STAFF_GROUP 
                            LEFT JOIN PRO_REPORT_DEPT T3 ON T3.ID=T1.DEPT 
                        WHERE T1.DEL_STATE > -1 " + STAFF_GROUP + @"  " + DEPT + @" 
                        ORDER BY T2.GROUP_NAME, T3.DEPT, T1.NAME, T1.USERNAME ";
        }

        public string UserViewByPermisID()
        {
            return @"SELECT T1.ID, T1.USERNAME, T1.E_MAIL, T1.NAME, T1.STAFF_GROUP, T1.REC_BY, CONVERT(CHAR(19),T1.REC_DATE,120) REC_DATE, 
                            T2.GROUP_NAME, T3.DEPT, T4.PERFORM, T4.PERMIS_NAME 
                        FROM PRO_REPORT_STAFF_USER T1 
                            LEFT JOIN PRO_REPORT_STAFF_GROUP T2 ON T2.ID=T1.STAFF_GROUP 
                            LEFT JOIN PRO_REPORT_DEPT T3 ON T3.ID=T1.DEPT 
                            LEFT JOIN PRO_REPORT_STAFF_PERMIS_CONTROL T4 ON T4.GROUP_NAME=T2.ID
                        WHERE T1.DEL_STATE > -1 AND T4.PERMIS_NAME = " + PERMIS_NAME + @" 
                        ORDER BY 2 ";
        }

        public string UserViewByOpeStaff()
        {
            return @"SELECT T1.ID, T1.USERNAME, T1.E_MAIL, T1.NAME, T1.STAFF_GROUP, T1.REC_BY, CONVERT(CHAR(19),T1.REC_DATE,120) REC_DATE, T3.DEPT
                        FROM PRO_REPORT_STAFF_USER T1 
                            LEFT JOIN PRO_REPORT_DEPT T3 ON T3.ID=T1.DEPT 
                        WHERE T1.DEL_STATE > -1 AND T1.USERNAME IN ('RP209038','RP07186','RP207361') 
                        ORDER BY 2 ";
        }

        public string ViewMailQA()
        {
            return @"SELECT T1.ID, T1.YTMT_ID, T1.NAME, T1.E_MAIL, T1.DEPT, T1.POSITION, 
                        T1.REC_BY, CONVERT(CHAR(19),T1.REC_DATE,120) REC_DATE, T1.MODIFY_BY, CONVERT(CHAR(19),T1.MODIFY_DATE,120) MODIFY_DATE, 
                        T2.DEPT DEPT_NAME, T3.NAME REC_BY_NAME 
                    FROM PRO_REPORT_OPERATOR_CARD_MAIL_QA T1 
                        LEFT JOIN PRO_REPORT_DEPT T2 ON T2.ID=T1.DEPT LEFT JOIN PRO_REPORT_STAFF_USER T3 ON T3.ID = T1.REC_BY 
                    WHERE T1.STATUS_DEL >= 0 
                    ORDER BY 1";
        }

        public string DepartmentView()
        {
            return @"SELECT * FROM PRO_REPORT_DEPT ORDER BY ID ";
        }

        public string DepartmentViewByID(string id)
        {
            return $@"SELECT * FROM PRO_REPORT_DEPT WHERE ID = " + id;
        }

        public string GroupView()
        {
            return @"SELECT ID, GROUP_NAME, DETAIL, REC_BY, CONVERT(CHAR(19),REC_DATE,120) REC_DATE, MODIFY_BY, CONVERT(CHAR(19),MODIFY_DATE,120) MODIFY_DATE 
                    FROM PRO_REPORT_STAFF_GROUP ORDER BY 2 ";
        }

        public string GroupViewByID()
        {
            return "SELECT * FROM PRO_REPORT_STAFF_GROUP WHERE ID = " + ID + " ";
        }

        public string GroupVeiwByName()
        {
            return "SELECT * FROM PRO_REPORT_STAFF_GROUP WHERE GROUP_NAME = '" + GROUP_NAME + "' ";
        }

        public string PermisView()
        {
            return @"SELECT ID, PERMIS_NAME, DETAIL, REC_BY, CONVERT(CHAR(19),REC_DATE,120) REC_DATE, MODIFY_BY, CONVERT(CHAR(19),MODIFY_DATE,120) MODIFY_DATE 
                    FROM PRO_REPORT_STAFF_PERMIS ORDER BY ID";
        }

        public string PermisViewByID()
        {
            return "SELECT * FROM PRO_REPORT_STAFF_PERMIS WHERE ID = " + ID + " ";
        }

        public string PermisViewByName()
        {
            return "SELECT * FROM PRO_REPORT_STAFF_PERMIS WHERE PERMIS_NAME = '" + PERMIS_NAME + "'";
        }

        public string PermisControlView()
        {
            if (GROUP_NAME == "" || GROUP_NAME == null) { GROUP_NAME = "0"; }
            return @"SELECT T1.ID, T1.PERMIS_NAME, T1.DETAIL, ISNULL(T2.PERFORM,0) PERFORM, T2.GROUP_NAME, T3.GROUP_NAME NAME 
                    FROM PRO_REPORT_STAFF_PERMIS T1 
                    LEFT JOIN PRO_REPORT_STAFF_PERMIS_CONTROL T2 ON T2.PERMIS_NAME=T1.ID AND T2.GROUP_NAME = " + GROUP_NAME + @" 
                    LEFT JOIN PRO_REPORT_STAFF_GROUP T3 ON T3.ID=T2.GROUP_NAME ";
        }

        public string PermisControlCheck()
        {
            if (GROUP_NAME == "" || GROUP_NAME == null) { GROUP_NAME = "0"; }
            return @"SELECT * FROM PRO_REPORT_STAFF_PERMIS_CONTROL
                        WHERE PERMIS_NAME = " + PERMIS_NAME + " AND GROUP_NAME = " + GROUP_NAME + " ";
        }

        public string PermisControl()
        {
            if (GROUP_NAME == "" || GROUP_NAME == null) { GROUP_NAME = "0"; }
            return @"SELECT T1.ID, T1.PERMIS_NAME, ISNULL(T2.PERFORM,0) PERFORM 
                    FROM PRO_REPORT_STAFF_PERMIS T1
                    LEFT JOIN PRO_REPORT_STAFF_PERMIS_CONTROL T2 ON T2.PERMIS_NAME=T1.ID AND T2.GROUP_NAME = " + GROUP_NAME + @" 
                    WHERE T1.ID = " + PERMIS_NAME + " ";
        }
        public string GetDeptNameByID()
        {
            return "SELECT * FROM PRO_REPORT_DEPT WHERE ID = " + ID + " ";
        }

    }


    public class MemberDB
    {
        public string? ID { get; set; }
        public string? USERNAME { get; set; }
        public string? PASSWORD { get; set; }
        public string? NAME { get; set; }
        public string? E_MAIL { get; set; }
        public string? DEPT { get; set; }
        public string? STAFF_GROUP { get; set; }
        public string? GROUP_NAME { get; set; }
        public string? GROUP_ID { get; set; }
        public string? DETAIL { get; set; }
        public string? DEPT_NAME { get; set; }
        public string? PERMIS_NAME { get; set; }
        public string? PERFORM { get; set; }
        public string? REC_BY { get; set; }
        public string? REC_DATE { get; set; }
        public string? MODIFY_BY { get; set; }
        public string? MODIFY_DATE { get; set; }
        public string? LOGON_DATE { get; set; }
        public string? LDAP_PATH { get; set; }
        public string? PLANT { get; set; }
        public string? PLANT_NAME { get; set; }
    }



    public class MemberGet
    {
        public string? txtID { get; set; }
        public string? txtUser { get; set; }
        public string? txtPassword { get; set; }
        public string? txtName { get; set; }
        public string? txtMail { get; set; }
        public string? txtDept { get; set; }
        public string? txtGroup { get; set; }
        public string? txtDetail { get; set; }
        public string? txtPermis { get; set; }
        public string? txtPerform { get; set; }
    }


}