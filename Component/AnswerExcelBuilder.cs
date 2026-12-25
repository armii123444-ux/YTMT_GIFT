using System.Globalization;
using ClosedXML.Excel;
using YTMT_GIFT.Models;

namespace YTMT_GIFT.Component
{
    public static class AnswerExcelBuilder
    {
        private static readonly string[] ShiftOrder = { "DAY", "A", "B", "C" };
        private static readonly XLColor Aqua      = XLColor.FromHtml("#4FA3A7");
        private static readonly XLColor AquaLight = XLColor.FromHtml("#E6F5F6");
        private static readonly XLColor Green     = XLColor.FromHtml("#E3F6EE");
        private static readonly XLColor Gold      = XLColor.FromHtml("#FFF4DC");
        private static readonly XLColor Line      = XLColor.FromHtml("#CFE7E8");

        private static string ShiftLabel(string? s)
        {
            var k = (s ?? "").Trim().ToUpperInvariant();
            return k switch { "DAY" => "Day", "A" or "B" or "C" => "กะ " + k, "" => "-", _ => k };
        }

        private static string StatusText(int status) => status == 2 ? "รับของแล้ว" : "ยังไม่รับของ";

        // shift = "" | DAY | A | B | C ,  status = "" | 1 | 2
        public static byte[] Build(string eventName, AnswerDetailModel model, string? shift, string? status)
        {
            var rows = model.Rows.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(shift))
                rows = rows.Where(r => string.Equals((r.ShiftNew ?? "").Trim(), shift.Trim(), StringComparison.OrdinalIgnoreCase));
            if (int.TryParse(status, out var st))
                rows = rows.Where(r => r.Status == st);

            var list = rows
                .OrderBy(r => { var i = Array.IndexOf(ShiftOrder, (r.ShiftNew ?? "").Trim().ToUpperInvariant()); return i < 0 ? 99 : i; })
                .ThenBy(r => r.EmpId)
                .ToList();
            var questions = model.Questions.OrderBy(q => q.No).ToList();

            using var wb = new XLWorkbook();
            BuildAnswerSheet(wb, eventName, questions, list, shift, status);
            BuildSummarySheet(wb, eventName, model);

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        // ===== Sheet 1: คำตอบรายคน =====
        private static void BuildAnswerSheet(XLWorkbook wb, string eventName, List<AnswerQuestionModel> questions,
                                             List<AnswerEmpRowModel> rows, string? shift, string? status)
        {
            var ws = wb.Worksheets.Add("คำตอบ");
            int lastCol = 5 + questions.Count;

            ws.Cell(1, 1).Value = eventName;
            ws.Range(1, 1, 1, lastCol).Merge().Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Aqua);

            var filters = new List<string>();
            if (!string.IsNullOrWhiteSpace(shift)) filters.Add(ShiftLabel(shift));
            if (int.TryParse(status, out var st)) filters.Add(StatusText(st));
            ws.Cell(2, 1).Value = $"ส่งออกเมื่อ {DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)}"
                                + (filters.Count > 0 ? " · เฉพาะ " + string.Join(", ", filters) : "")
                                + $" · ทั้งหมด {rows.Count} คน";
            ws.Range(2, 1, 2, lastCol).Merge().Style.Font.SetFontColor(XLColor.Gray);

            const int head = 4;
            var headers = new List<string> { "#", "รหัสพนักงาน", "ชื่อ-นามสกุล", "กะ", "สถานะ" };
            headers.AddRange(questions.Select(q => $"Q{q.No}. {q.Text}"));
            for (int c = 0; c < headers.Count; c++) ws.Cell(head, c + 1).Value = headers[c];

            ws.Range(head, 1, head, lastCol).Style
              .Font.SetBold().Font.SetFontColor(XLColor.White)
              .Fill.SetBackgroundColor(Aqua)
              .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
              .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
              .Alignment.SetWrapText(true);

            int r = head + 1;
            for (int i = 0; i < rows.Count; i++, r++)
            {
                var x = rows[i];
                ws.Cell(r, 1).Value = i + 1;
                ws.Cell(r, 2).SetValue(x.EmpId ?? "");      // ข้อความ: เลข 0 นำหน้าไม่หาย
                ws.Cell(r, 3).SetValue(x.EmpName ?? "");
                ws.Cell(r, 4).SetValue(ShiftLabel(x.ShiftNew));
                ws.Cell(r, 5).SetValue(StatusText(x.Status));
                ws.Cell(r, 5).Style.Fill.SetBackgroundColor(x.Status == 2 ? Green : Gold);

                for (int q = 0; q < questions.Count; q++)
                {
                    string? ans = null;
                    x.Answers?.TryGetValue(questions[q].Id, out ans);
                    ws.Cell(r, 6 + q).SetValue(ans ?? "");  // เก็บเป็นข้อความ ไม่ถูกตีความเป็นสูตร
                }
            }

            if (rows.Count == 0)
            {
                ws.Cell(r, 1).Value = "ไม่พบข้อมูล";
                ws.Range(r, 1, r, lastCol).Merge().Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                r++;
            }

            ws.Range(head, 1, r - 1, lastCol).Style
              .Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorder(XLBorderStyleValues.Thin)
              .Border.SetOutsideBorderColor(Line).Border.SetInsideBorderColor(Line);
            ws.Range(head + 1, 1, r - 1, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Range(head + 1, 4, r - 1, 5).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            if (rows.Count > 0) ws.Range(head, 1, r - 1, lastCol).SetAutoFilter();
            ws.SheetView.FreezeRows(head);
            ws.SheetView.FreezeColumns(3);

            ws.Columns(1, 5).AdjustToContents();
            for (int c = 6; c <= lastCol; c++)
            {
                ws.Column(c).AdjustToContents();
                if (ws.Column(c).Width > 40) ws.Column(c).Width = 40;
                ws.Column(c).Style.Alignment.SetWrapText(true);
            }
            ws.Row(head).Height = 32;
        }

        // ===== Sheet 2: สรุปตามกะ =====
        private static void BuildSummarySheet(XLWorkbook wb, string eventName, AnswerDetailModel model)
        {
            var ws = wb.Worksheets.Add("สรุปตามกะ");
            ws.Cell(1, 1).Value = eventName + " · สรุปตามกะ";
            ws.Range(1, 1, 1, 7).Merge().Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Aqua);

            string[] headers = { "กะ", "วันที่แจก", "เวลา", "ลงทะเบียน", "รับของแล้ว", "ยังไม่รับ", "% รับแล้ว" };
            for (int c = 0; c < headers.Length; c++) ws.Cell(3, c + 1).Value = headers[c];
            ws.Range(3, 1, 3, 7).Style.Font.SetBold().Font.SetFontColor(XLColor.White)
              .Fill.SetBackgroundColor(Aqua).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            var sch = (model.Schedules ?? new())
                .GroupBy(s => (s.Shift ?? "").Trim().ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.First());

            int r = 4;
            foreach (var key in ShiftOrder)
            {
                var rows = model.Rows.Where(x => (x.ShiftNew ?? "").Trim().ToUpperInvariant() == key).ToList();
                sch.TryGetValue(key, out var s);
                WriteSummaryRow(ws, r++, ShiftLabel(key), s, rows.Count, rows.Count(x => x.Status == 2));
            }

            var other = model.Rows.Where(x => !ShiftOrder.Contains((x.ShiftNew ?? "").Trim().ToUpperInvariant())).ToList();
            if (other.Count > 0) WriteSummaryRow(ws, r++, "ไม่ระบุกะ", null, other.Count, other.Count(x => x.Status == 2));

            WriteSummaryRow(ws, r, "รวม", null, model.Rows.Count, model.Rows.Count(x => x.Status == 2));
            ws.Range(r, 1, r, 7).Style.Font.SetBold().Fill.SetBackgroundColor(AquaLight);

            ws.Range(3, 1, r, 7).Style
              .Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorder(XLBorderStyleValues.Thin)
              .Border.SetOutsideBorderColor(Line).Border.SetInsideBorderColor(Line);
            ws.Range(4, 2, r, 7).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Columns(1, 7).AdjustToContents();
        }

        private static void WriteSummaryRow(IXLWorksheet ws, int r, string label, AnswerScheduleModel? s, int total, int done)
        {
            ws.Cell(r, 1).Value = label;
            ws.Cell(r, 2).Value = FormatDate(s?.Date);
            ws.Cell(r, 3).Value = string.IsNullOrEmpty(s?.StartTime) ? "-"
                                : s!.StartTime + (string.IsNullOrEmpty(s.EndTime) ? "" : " - " + s.EndTime);
            ws.Cell(r, 4).Value = total;
            ws.Cell(r, 5).Value = done;
            ws.Cell(r, 6).Value = total - done;
            ws.Cell(r, 7).Value = total == 0 ? 0 : (double)done / total;
            ws.Cell(r, 7).Style.NumberFormat.Format = "0.0%";
            ws.Range(r, 4, r, 6).Style.NumberFormat.Format = "#,##0";
        }

        private static string FormatDate(string? d)
            => DateTime.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var x)
                ? x.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "-";
    }
}