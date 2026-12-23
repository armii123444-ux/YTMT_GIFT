using System.Globalization;
using YTMT_GIFT.Models;

namespace YTMT_GIFT.Component
{
    public static class ActivityChangeLog
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static string YN(bool b) => b ? "ใช่" : "ไม่ใช่";
        private static string Time(string? s) => TimeSpan.TryParse(s, Inv, out var t) ? t.ToString(@"hh\:mm", Inv) : "";

        public static string Build(ActivityDetailDto old, AddActivityModel m)
        {
            var c = new List<string>();

            // ===== ชื่อกิจกรรม =====
            var newName = (m.EVENT_NAME ?? "").Trim();
            if (old.EventName != newName)
                c.Add($"ชื่อ: '{old.EventName}' → '{newName}'");

            // ===== คำมั่นสัญญา =====
            int newPromiseSize = m.PROMISE_SIZE_DIGITS ?? 100;
            if (old.EventAdditional != m.EVENT_ADDITIONAL)
                c.Add($"คำมั่นสัญญา: {YN(old.EventAdditional)} → {YN(m.EVENT_ADDITIONAL)}");
            else if (m.EVENT_ADDITIONAL && old.Promise != null && old.Promise.SizeDigits != newPromiseSize)
                c.Add($"ตัวอักษรคำมั่นสัญญา: {old.Promise.SizeDigits} → {newPromiseSize}");

            // ===== กะ (เทียบตาม SHIFT_WORK) =====
            var oldSch = old.Schedules.GroupBy(s => s.ShiftWork).ToDictionary(g => g.Key, g => g.First());
            foreach (var s in m.Schedules.Where(x => x.SHIFT_WORK.HasValue))
            {
                var newDate = s.SCHEDULE_DATE?.ToString("yyyy-MM-dd", Inv) ?? "";
                var newTime = $"{Time(s.START_TIME)}-{Time(s.END_TIME)}";

                if (!oldSch.TryGetValue(s.SHIFT_WORK!.Value, out var o))
                {
                    c.Add($"เพิ่มกะ {s.SHIFT_WORK}: {newDate} {newTime}");
                    continue;
                }
                var oldTime = $"{o.StartTime}-{o.EndTime}";
                if (o.ScheduleDate != newDate) c.Add($"กะ {s.SHIFT_WORK} วันที่: {o.ScheduleDate} → {newDate}");
                if (oldTime != newTime)        c.Add($"กะ {s.SHIFT_WORK} เวลา: {oldTime} → {newTime}");
            }

            // ===== คำถาม (เทียบตาม ID) =====
            var oldQ = old.Questions.ToDictionary(q => q.Id);
            var kept = new HashSet<int>();
            int no = 0;
            foreach (var q in m.Questions)
            {
                no++;
                var text = (q.QUESTION ?? "").Trim();
                var size = q.SIZE_DIGITS ?? 100;
                var req  = q.SEQ_QUSETION ?? false;

                if (q.ID is int qid && oldQ.TryGetValue(qid, out var o))
                {
                    kept.Add(qid);
                    var d = new List<string>();
                    if (o.Question != text)  d.Add($"'{o.Question}' → '{text}'");
                    if (o.SizeDigits != size) d.Add($"ตัวอักษร {o.SizeDigits} → {size}");
                    if (o.Required != req)    d.Add($"ต้องตอบ {YN(o.Required)} → {YN(req)}");
                    if (d.Count > 0) c.Add($"คำถามข้อ {no}: {string.Join(", ", d)}");
                }
                else
                {
                    c.Add($"เพิ่มคำถามข้อ {no}: '{text}' (ตัวอักษร {size}, ต้องตอบ {YN(req)})");
                }
            }
            foreach (var o in old.Questions.Where(q => !kept.Contains(q.Id)))
                c.Add($"ลบคำถาม: '{o.Question}'");

            return c.Count == 0 ? "ไม่มีการเปลี่ยนแปลง" : string.Join(" | ", c);
        }
    }
}