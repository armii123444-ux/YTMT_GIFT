using System.Net.Mail;
using System.Net;
using System.Text;
using System.Web;
using System.Globalization;

namespace YTMT_GIFT.Component
{
    public class ControlAll
    {
        String SmtpIP = "10.102.1.56",
            MailFromAddress = "productionreport@th.yokohamatire.com", MailFromName = "Production Report",
            MailFromAdrAdmin = "production_admin@th.yokohamatire.com", MailFromNameAdmin = "Production Admin";
        public String MailAdmin = "chayanat_y@th.yokohamatire.com",
            comName = "", ipCheck = "", ipUse = "",
            LogoYoko = "<img src='https://raw.githubusercontent.com/YTMTDevelopment/logo/refs/heads/main/yokohama_logo_light_it_red.png' style='max-width:244px; margin-top:8px;' />";

        public Int32 MailCnt = 0;
        private String resultMail = "", IPmail = "10.102.1.13";//"smtp-relay.gmail.com";//"10.1.6.25";//"10.102.1.110";
        Int32 MailSentAll = 1;// 0=ทดสอบส่งหา Admin เท่านั้น, 1=ส่งจริงทุกคน
        public async Task<String> MailSendCC(String sendTo, String subjt, String content, String MailCC, String SendFrom, String SendFromName)
        {
            MailCnt++;
            if (MailSentAll == 0) { content += "<hr />To: " + sendTo + "<br />Cc: " + MailCC; sendTo = MailAdmin; MailCC = ""; }
            String comName = "", ipName = ""; sendTo = sendTo + ","; MailCC = MailCC + ",";
            try { comName = Dns.GetHostName(); ipName = MyIPAddress(); }
            catch (Exception) { }
            resultMail = "";
            content = content + "<hr /><b>IT Development System</b><br />" +
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", new CultureInfo("en-GB")) +
                "<br /><br /><b>Send from Server: </b><br />Computer name: " + comName + "<br />IP: " + ipName;
            MailMessage mailObj = new MailMessage();
            mailObj.From = new MailAddress(SendFrom, SendFromName);
            for (int i = 0; i <= sendTo.Split(',').Length; i++)
            {
                try
                {
                    if (sendTo.Split(',')[i].Trim() == "" || sendTo.Split(',')[i].Trim() == null) { }
                    else { mailObj.To.Add(new MailAddress(sendTo.Split(',')[i])); }
                }
                catch (Exception) { }
            }
            try
            {
                for (int i = 0; i <= MailCC.Split(',').Length; i++)
                {
                    try
                    {
                        if (MailCC.Split(',')[i].Trim() == "" || MailCC.Split(',')[i].Trim() == null) { }
                        else { mailObj.CC.Add(new MailAddress(MailCC.Split(',')[i])); }
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
            mailObj.Bcc.Add(new MailAddress(MailAdmin));
            mailObj.Subject = subjt; mailObj.Body = HttpUtility.HtmlDecode(content);
            mailObj.IsBodyHtml = true;
            mailObj.SubjectEncoding = Encoding.UTF8;
            mailObj.BodyEncoding = Encoding.UTF8;
            SmtpClient SMTPServer = new SmtpClient(IPmail);
            try
            {
                await SMTPServer.SendMailAsync(mailObj);
                resultMail = "Complete";
                //await LogMail(sendTo, SendFrom, subjt, content, MailCC, "OK", IPmail, MailCnt);
            }
            catch (Exception ex)
            {
                resultMail = "Error " + ex.Message;
                //await LogMail(sendTo, SendFrom, subjt, content, MailCC, ex.Message, IPmail, MailCnt);
                if (MailCnt <= 2)// กรณีส่งไม่ผ่านให้เรียกซ้ำได้ไม่เกิน 2 ครั้ง
                {
                    resultMail = await MailSendCC(sendTo, subjt, content, MailCC, SendFrom, SendFromName);
                }
            }
            return resultMail;
        }

        public async Task MailSendProReport(String MailTo, String Subject, String ContentMail)
        {
            MailMessage mMessage = new MailMessage();
            mMessage.From = new MailAddress(MailFromAddress, MailFromName);
            for (int i = 0; i <= MailTo.Split(',').Length; i++)
            {
                try
                {
                    mMessage.To.Add(new MailAddress(MailTo.Split(',')[i]));
                }
                catch (Exception) { }
            }
            mMessage.Subject = Subject; mMessage.Body = ContentMail;
            mMessage.IsBodyHtml = true;
            mMessage.SubjectEncoding = Encoding.UTF8; mMessage.BodyEncoding = Encoding.UTF8;
            SmtpClient smtpClient = new SmtpClient(SmtpIP);
            try
            {
                await smtpClient.SendMailAsync(mMessage);
            }
            catch (Exception) { }
        }


        public async Task MailSendAdmin(String MailTo, String Subject, String ContentMail)
        {
            MailMessage mMessage = new MailMessage();
            mMessage.From = new MailAddress(MailFromAdrAdmin, MailFromNameAdmin);
            for (int i = 0; i <= MailTo.Split(',').Length; i++)
            {
                try
                {
                    mMessage.To.Add(new MailAddress(MailTo.Split(',')[i]));
                }
                catch (Exception) { }
            }
            mMessage.Subject = Subject; mMessage.Body = ContentMail;
            mMessage.IsBodyHtml = true;
            mMessage.SubjectEncoding = Encoding.UTF8; mMessage.BodyEncoding = Encoding.UTF8;
            SmtpClient smtpClient = new SmtpClient(SmtpIP);
            try
            {
                await smtpClient.SendMailAsync(mMessage);
            }
            catch (Exception) { }
        }

        public String MyIPAddress()
        {
            try
            {
                for (Int32 i = 0; i <= Dns.GetHostByName(comName).AddressList.Length; i++)
                {
                    try
                    {
                        ipCheck = Dns.GetHostByName(comName).AddressList[i].ToString();
                        if (ipCheck.Substring(0, 7) == "10.102.")
                        {
                            ipUse = ipCheck;
                            i = Dns.GetHostByName(comName).AddressList.Length;
                        }
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
            return ipUse;
        }

        public String OptSelect(String opt, String val)
        {
            String data1 = "";
            if (opt == val) { data1 = "selected"; } else { data1 = ""; }
            return data1;
        }

        public String NullBREdit(String data)
        {
            if (data == "" || data == null) { } else { data = "<br /><i class=\"fa fa-edit\"></i>" + data; }
            return data;
        }

        public string CssColorDiff(int Diff)
        {
            string css = "";
            if(Diff < 0) { css = "txt_red"; }else if(Diff == 0) { css = ""; } else { css = "txt_blue"; }
            return css;
        }

        public string CssStatus(string Staus)
        {
            string css = "";
            switch (Staus)
            {
                case "1": css = "bg_red txt_color_white"; break;
                case "2": css = "bg_orange"; break;
                case "3": css = "bg_green"; break;
                case "4": css = "bg_cyan"; break;
            }
            return css;
        }
        public string SubStr(string Val, int Start, int End)
        {
            try
            {
                if (Val.Length < End) { End = Val.Length; }
                try { Val = Val.Substring(Start, End); }
                catch (Exception) { }
            }
            catch (Exception) { }
            return Val;
        }

        public int conToInt(string text)//Convert String to INT
        {
            int con = 0;
            try
            {
                con = Convert.ToInt32(text);
            }
            catch (FormatException)
            {
                con = 0;
            }
            return con;
        }

        public Decimal conToDecimal(String text)
        {
            Decimal con = 0;
            try
            {
                con = Convert.ToDecimal(text);
            }
            catch (FormatException)
            {
                con = 0;
            }
            return con;
        }

        public double conToDouble(string text)
        {
            double con = 0;
            try
            {
                con = Convert.ToDouble(text);
            }
            catch (FormatException)
            {
                con = 0;
            }
            return con;
        }

        //Convert Data From "20170704" to "2017/07/04"
        public string conToDate(string date)
        {
            string dateOK = "",
                y = date.Substring(0, 4), m = date.Substring(4, 2), d = date.Substring(6, 2),
                dd = "/";
            dateOK = y + dd + m + dd + d;
            return dateOK;
        }

        public string RandomKey()
        {
            string Key = "";
            Guid g = Guid.NewGuid();
            Key = Convert.ToBase64String(g.ToByteArray()); Key = Key.Replace("=", ""); Key = Key.Replace("+", "");
            return Key;
        }

        Random ran = new Random();
        public string RandomStr()
        {
            string chars = "abcdefghijklmnopqrstuvwxyz0123456789";
            return new string(Enumerable.Repeat(chars, 8).Select(s => s[ran.Next(s.Length)]).ToArray());
        }

        string PatchUrl = "/checksheet/";

        public string DTPicker()
        {
            return "<script src=\"" + PatchUrl + "lib/date_picker/assets/highlight/highlight.pack.js\"></script> \n " +
                    "<script src=\"" + PatchUrl + "lib/date_picker/bower_components/flatpickr/dist/flatpickr.js\"></script> \n" +
                    "<script src=\"" + PatchUrl + "lib/date_picker/assets/js/site.js\"></script> \n" +
                    "<script src=\"" + PatchUrl + "lib/date_picker/assets/js/table-of-contents.js\"></script> \n";
        }

        public string DTPickerCSS()
        {
            return "<link id=\"cal_style\" rel=\"stylesheet\" type=\"text/css\" href=\"" + PatchUrl + "lib/date_picker/bower_components/flatpickr/dist/flatpickr.css?ver=0.0.0.1\">";
        }

        public string DTPickerjQuery()
        {
            return " <link href=\"" + PatchUrl + "lib/jquery-ui.min.css\" rel=\"stylesheet\" /> " +
                    " <script src=\"" + PatchUrl + "lib/datepicker.js\"></script> ";
        }

        public string DropdownSetting(string html)
        {
            if (html == "" || html == null) { }
            else
            {
                html = "<div class=\"dropdown\">" +
                                "<a class='btn btn-default btn-sm dropdown-toggle' data-toggle='dropdown' aria-haspopup='true' aria-expanded='false'>" +
                                "<i class='fa fa-cog'></i></a>" +
                                "</a>" +
                                "<div class='dropdown-menu' aria-labelledby='dropdownMenuLink'>" +
                                    html +
                                "</div>" +
                            "</div>";
            }
            return html;
        }

        public string DropdownItem(string html, string fa, string val)
        {
            return "<a class=\"dropdown-item\" " + html + "> <i class=\"fa " + fa + "\"></i> " + val + "</a>";
        }

        public string BtnDefault(string html, string fa, string val)
        {
            return "<button type=\"button\" class=\"btn btn-default\" " + html + "><i class=\"fa " + fa + "\"></i> " + val + "</button>";
        }

        public string BtnDefault(string html, string fa, string val, string tooltip)
        {
            return "<button type=\"button\" class=\"btn btn-default\" " + html +
                " data-toggle=\"tooltip\" title=\"" + tooltip + "\"><i class=\"fa " + fa + "\"></i> " + val + "</button>";
        }

        public string BtnDefaultSM(string html, string fa, string val)
        {
            return "<button type=\"button\" class=\"btn btn-default btn-sm\" " + html + "><i class=\"fa " + fa + "\"></i> " + val + "</button>";
        }


    }
}
