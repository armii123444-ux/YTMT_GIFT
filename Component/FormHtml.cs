using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace YTMT_GIFT.Component
{
    public class FormHtml
    {

        public String SelectOption(String sName, Array db, Int32 value, Int32 opt, String seleced)//Select Option
        {
            /*  1. Select Name
                2. Array (for Select Option)
                Option Split[0], Split[1]*/
            String Html = "<select class=\"form-control\" name=\"" + sName + "\" id=\"" + sName + "\"> <option value=\"\"></option>\n";
            String focus = "";//for Selected
            foreach (String h in db)
            {
                if (seleced == h.Split('|')[value])
                {
                    focus = "selected";
                }
                else { focus = ""; }
                Html += "<option value=\"" + h.Split('|')[value] + "\" " + focus + ">" + h.Split('|')[opt] + "</option>\n";
            }
            Html += "</select>";
            return Html;
        }

        public String SelectOptionMC(String sName, Array db, Int32 value, Int32 opt, String seleced)//Select Option
        {
            /*  1. Select Name
                2. Array (for Select Option)
                Option Split[0], Split[1]*/
            String Html = "<select class=\"form-control\" name=\"" + sName + "\" id=\"" + sName + "\"> <option value=\"\"></option>\n";
            String focus = "";//for Selected
            foreach (String h in db)
            {
                if (seleced == h.Split('|')[value])
                {
                    focus = "selected";
                }
                else { focus = ""; }
                Html += "<option value=\"" + h.Split('|')[value] + "\" " + focus + ">" + h.Split('|')[opt] + "</option>\n";
            }
            if (seleced == "NULL") { focus = "selected"; }
            Html += "<option value=\"NULL\" " + focus + ">NULL</option>\n";
            Html += "</select>";
            return Html;
        }

        public String SelectOptionPermis(String sName, Array db, Int32 value, Int32 opt, String js, String seleced)//Select Option
        {
            String style = "";
            if (seleced == "0") { style = " style=\"background:#ff0000; color:#ffffff;\" "; } else { style = ""; }
            String Html = "<select class=\"form-control\" name=\"" + sName + "\" id=\"" + sName + "\" onChange=\"" + js + "\" " + style + ">\n";
            String focus = "";//for Selected
            foreach (String h in db)
            {
                if (seleced == h.Split('|')[value])
                {
                    focus = "selected";
                }
                else { focus = ""; }
                try
                {
                    if (h.Split('|')[value] == "0" || h.Split('|')[value] == "") { style = " style=\"background:#ff0000; color:#ffffff;\" "; } else { style = ""; }
                    Html += "<option value=\"" + h.Split('|')[value] + "\" " + style + " " + focus + " >" + h.Split('|')[opt] + "</option>\n";
                }
                catch (Exception) { }
            }
            Html += "</select>";
            return Html;
        }

        public String SelectOptionJs(String sName, Array db, Int32 value, Int32 opt, String js, String seleced)//Select Option
        {
            /*  1. Select Name
                2. Array (for Select Option)
                Option Split[0], Split[1]*/
            String Html = "<select class=\"form-control\" name=\"" + sName + "\" id=\"" + sName + "\" onChange=\"" + js + "\">\n<option value=\"\"></option>\n";
            String focus = "";//for Selected
            foreach (String h in db)
            {
                if (seleced == h.Split('|')[value])
                {
                    focus = "selected";
                }
                else { focus = ""; }
                try
                {
                    Html += "<option value=\"" + h.Split('|')[value] + "\" " + focus + ">" + h.Split('|')[opt] + "</option>\n";
                }
                catch (NullReferenceException)
                {
                }
            }
            Html += "</select>";
            return Html;
        }

        public String SelectOptionJs(String sName, Array db, Int32 value, Int32 opt, String js, String seleced, String size)//Select Option
        {
            /*  1. Select Name
                2. Array (for Select Option)
                Option Split[0], Split[1]*/
            String Html = "<select class=\"form-control\" name=\"" + sName + "\" id=\"" + sName + "\" onChange=\"" + js + "\">\n<option value=\"\"></option>\n";
            String focus = "";//for Selected
            foreach (String h in db)
            {
                if (seleced == h.Split('|')[value])
                {
                    focus = "selected";
                }
                else { focus = ""; }
                try
                {
                    Html += "<option value=\"" + h.Split('|')[value] + "\" " + focus + ">" + h.Split('|')[opt] + "</option>\n";
                }
                catch (NullReferenceException)
                {
                }
            }
            Html += "</select>";
            return Html;
        }

        public String inputFeild(String fName, String fValue, String size)
        {
            String Html = "<input type=\"text\" class=\"form-control\" name=\"" + fName + "\" id=\"" + fName + "\" value=\"" + fValue + "\" style=\"width:" + size + "px;\">\n";
            return Html;
        }

        public String inputFeildHolder(String fName, String fValue, String size, String Holder)
        {
            String Html = "<input type=\"text\" class=\"form-control\" name=\"" + fName + "\" id=\"" + fName + "\" value=\"" + fValue + "\" placeholder=\"" + Holder + "\"  style=\"width:" + size + "px;\">\n";
            return Html;
        }

        public String inputFeildHolderHtml(String fName, String fValue, String size, String Holder, String HtmlData)
        {
            String Html = "<input type=\"text\" class=\"form-control\" name=\"" + fName + "\" id=\"" + fName + "\" value=\"" + fValue + "\" placeholder=\"" + Holder + "\"  style=\"width:" + size + "px;\" " + HtmlData + ">\n";
            return Html;
        }

        public String inputPassword(String fName, String fValue, String size, String Holder)
        {
            String Html = "<input type=\"password\" class=\"form-control\" name=\"" + fName + "\" id=\"" + fName + "\" value=\"" + fValue + "\" placeholder=\"" + Holder + "\"  style=\"width:" + size + "px;\">\n";
            return Html;
        }

        public String Button(String id, String css, String html, String icon, String val)
        {
            return "<button type=\"button\" id=\"" + id + "\" class=\"" + css + "\" " + html + "><i class=\"" + icon + "\"></i> " + val + "</button>";
        }


    }
}