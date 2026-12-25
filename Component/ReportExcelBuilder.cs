using ClosedXML.Excel;
using System.Globalization;
using YTMT_GIFT.Models;

namespace YTMT_GIFT.Component
{
    
    public static class ReportExcelBuilder
    {
        private static readonly (string Key, string Label)[] Shifts =
            { ("DAY", "Day"), ("A", "กะ A"), ("B", "กะ B"), ("C", "กะ C") };

        private static readonly XLColor Aqua = XLColor.FromHtml("#4FA3A7");
        private static readonly XLColor AquaLight = XLColor.FromHtml("#E6F4F4");
        private static readonly XLColor Green = XLColor.FromHtml("#DFF3E4");
        private static readonly XLColor Gold = XLColor.FromHtml("#FFF1CC");
        private static readonly XLColor Red = XLColor.FromHtml("#FDE2E1");
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static byte[] Build(ReportDataModel data, int year, int month, string? eventName)
        {
            var events = data.Events ?? new List<ReportEventModel>();
            var rows = data.Rows ?? new List<ReportRowModel>();
            var period = $"{month:00}/{year}";
            var scope = string.IsNullOrWhiteSpace(eventName) ? "ทุกกิจกรรม" : eventName;

            using var wb = new XLWorkbook();
            BuildSummary(wb.Worksheets.Add("สรุป"), events, rows, period, scope);
            BuildDetail(wb.Worksheets.Add("รายชื่อ"), events, rows, period, scope);

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        // ===== Sheet 1: สรุปตามกิจกรรม × กะ =====
        private static void BuildSummary(IXLWorksheet ws, List<ReportEventModel> events,
            List<ReportRowModel> rows, string period, string scope)
        {
            string[] heads = { "กิจกรรม", "กะ", "วันแจกของ", "ทั้งหมด", "รับแล้ว", "ยังไม่รับ", "ยังไม่ลงทะเบียน", "% รับแล้ว" };
            int r = WriteTitle(ws, "สรุปการรับของขวัญ", period, scope, heads.Length);
            WriteHeader(ws, r, heads);
            int headerRow = r++;

            foreach (var ev in events)
            {
                var evRows = rows.Where(x => x.EventId == ev.Id).ToList();
                int start = r;

                foreach (var (key, label) in Shifts)
                {
                    var list = evRows.Where(x => ShiftKey(x.Shift) == key).ToList();
                    string? date = ev.Schedules != null && ev.Schedules.TryGetValue(key, out var d) ? d : null;
                    WriteCountRow(ws, r++, ev.Name, label, FormatDate(date), list, false);
                }
                var other = evRows.Where(x => ShiftKey(x.Shift) == null).ToList();
                if (other.Count > 0) WriteCountRow(ws, r++, ev.Name, "ไม่ระบุกะ", "", other, false);

                WriteCountRow(ws, r, ev.Name, "รวม", "", evRows, true);
                ws.Range(start, 1, r, 1).Merge().Style.Alignment.SetVertical(XLAlignmentVerticalValues.Top);
                r++;
            }

            WriteCountRow(ws, r, "รวมทั้งหมด", "", "", rows, true);
            ws.Range(r, 1, r, 3).Merge();
            ws.Range(r, 1, r, heads.Length).Style.Fill.SetBackgroundColor(Aqua).Font.SetFontColor(XLColor.White);

            var table = ws.Range(headerRow, 1, r, heads.Length);
            table.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorder(XLBorderStyleValues.Thin);
            ws.SheetView.FreezeRows(headerRow);
            ws.Column(1).Width = 40;
            ws.Column(1).Style.Alignment.SetWrapText(true);
            ws.Column(2).Width = 12;
            ws.Column(3).Width = 14;
            for (int c = 4; c <= heads.Length; c++) ws.Column(c).Width = 16;
        }

        private static void WriteCountRow(IXLWorksheet ws, int r, string? name, string shift, string date,
            List<ReportRowModel> list, bool bold)
        {
            int received = list.Count(x => x.Status == 2);
            int pending = list.Count(x => x.Status == 1);
            int unreg = list.Count(x => x.Status != 1 && x.Status != 2);

            ws.Cell(r, 1).SetValue(name ?? "");
            ws.Cell(r, 2).SetValue(shift);
            ws.Cell(r, 3).SetValue(date);
            ws.Cell(r, 4).SetValue(list.Count);
            ws.Cell(r, 5).SetValue(received);
            ws.Cell(r, 6).SetValue(pending);
            ws.Cell(r, 7).SetValue(unreg);
            ws.Cell(r, 8).SetValue(list.Count == 0 ? 0 : (double)received / list.Count);

            ws.Range(r, 2, r, 3).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Range(r, 4, r, 7).Style.NumberFormat.SetFormat("#,##0");
            ws.Cell(r, 8).Style.NumberFormat.SetFormat("0.0%");
            if (bold) ws.Range(r, 2, r, 8).Style.Font.SetBold(true).Fill.SetBackgroundColor(AquaLight);
        }

        // ===== Sheet 2: รายชื่อทั้งหมด =====
        private static void BuildDetail(IXLWorksheet ws, List<ReportEventModel> events,
            List<ReportRowModel> rows, string period, string scope)
        {
            string[] heads = { "#", "กิจกรรม", "รหัสพนักงาน", "ชื่อ-สกุล", "แผนก", "กะ", "สถานะ", "เวลารับ" };
            int r = WriteTitle(ws, "รายชื่อพนักงาน", period, scope, heads.Length);
            WriteHeader(ws, r, heads);
            int headerRow = r++;

            var order = events.Select((e, i) => (e.Id, i)).ToDictionary(x => x.Id, x => x.i);
            var sorted = rows
                .OrderBy(x => order.TryGetValue(x.EventId, out var i) ? i : int.MaxValue)
                .ThenBy(x => ShiftOrder(x.Shift))
                .ThenBy(x => x.EmpId);

            int no = 1;
            foreach (var x in sorted)
            {
                ws.Cell(r, 1).SetValue(no++);
                ws.Cell(r, 2).SetValue(x.EventName ?? "");
                ws.Cell(r, 3).SetValue(x.EmpId ?? "");   // เป็น text จึงไม่ตัดเลข 0 ข้างหน้า
                ws.Cell(r, 4).SetValue(x.Name ?? "");
                ws.Cell(r, 5).SetValue(x.Dept ?? "");
                ws.Cell(r, 6).SetValue(ShiftLabel(x.Shift));

                var (text, color) = x.Status switch
                {
                    2 => ("รับแล้ว", Green),
                    1 => ("ยังไม่รับ", Gold),
                    _ => ("ยังไม่ลงทะเบียน", Red)
                };
                ws.Cell(r, 7).SetValue(text).Style.Fill.SetBackgroundColor(color);

                if (x.Status == 2 && x.ReceivedAt.HasValue)
                    ws.Cell(r, 8).SetValue(x.ReceivedAt.Value).Style.DateFormat.SetFormat("dd/MM/yyyy HH:mm");
                r++;
            }

            int last = Math.Max(r - 1, headerRow);
            var table = ws.Range(headerRow, 1, last, heads.Length);
            table.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorder(XLBorderStyleValues.Thin);
            table.SetAutoFilter();
            ws.Range(headerRow + 1, 1, last, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Range(headerRow + 1, 3, last, 3).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Range(headerRow + 1, 6, last, 8).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.SheetView.Freeze(headerRow, 4);

            ws.Columns(1, heads.Length).AdjustToContents(headerRow, last);
            ws.Column(1).Width = 6;
            if (ws.Column(2).Width > 40) ws.Column(2).Width = 40;
            if (ws.Column(5).Width > 35) ws.Column(5).Width = 35;
            ws.Column(8).Width = Math.Max(ws.Column(8).Width, 18);
        }

        // ===== Helpers =====
        private static int WriteTitle(IXLWorksheet ws, string title, string period, string scope, int cols)
        {
            ws.Cell(1, 1).SetValue(title).Style.Font.SetBold(true).Font.SetFontSize(16).Font.SetFontColor(Aqua);
            ws.Cell(2, 1).SetValue($"เดือน: {period}   กิจกรรม: {scope}");
            ws.Cell(3, 1).SetValue($"Export: {DateTime.Now.ToString("dd/MM/yyyy HH:mm", Inv)}");
            ws.Range(1, 1, 1, cols).Merge();
            ws.Range(2, 1, 2, cols).Merge();
            ws.Range(3, 1, 3, cols).Merge();
            ws.Range(2, 1, 3, 1).Style.Font.SetFontColor(XLColor.Gray);
            return 5;
        }

        private static void WriteHeader(IXLWorksheet ws, int r, string[] heads)
        {
            for (int i = 0; i < heads.Length; i++) ws.Cell(r, i + 1).SetValue(heads[i]);
            ws.Range(r, 1, r, heads.Length).Style
                .Font.SetBold(true).Font.SetFontColor(XLColor.White)
                .Fill.SetBackgroundColor(Aqua)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        }

        private static string? ShiftKey(string? s)
        {
            var k = (s ?? "").Trim().ToUpperInvariant();
            return Shifts.Any(x => x.Key == k) ? k : null;
        }

        private static int ShiftOrder(string? s)
        {
            var k = ShiftKey(s);
            return k == null ? 99 : Array.FindIndex(Shifts, x => x.Key == k);
        }

        private static string ShiftLabel(string? s)
        {
            var k = ShiftKey(s);
            return k == null ? (string.IsNullOrWhiteSpace(s) ? "ไม่ระบุกะ" : s.Trim()) : Shifts.First(x => x.Key == k).Label;
        }

        private static string FormatDate(string? d) =>
            DateTime.TryParse(d, Inv, DateTimeStyles.None, out var dt) ? dt.ToString("dd/MM/yyyy", Inv) : "";
    }



}
