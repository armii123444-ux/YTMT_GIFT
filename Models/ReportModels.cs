namespace YTMT_GIFT.Models
{
    public class ReportEventOptionModel
    {
        public int Id { get; set; }
        public string? Name { get; set; }
    }

    public class ReportEventModel
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public DateTime? RecDate { get; set; }
        public Dictionary<string, string?> Schedules { get; set; } = new();   // key: DAY / A / B / C
    }

    public class ReportRowModel
    {
         public int EventId { get; set; }
    public string? EventName { get; set; }
    public string? EmpId { get; set; }
    public string? Name { get; set; }
    public string? Dept { get; set; }
    public string? Shift { get; set; }
    public int Status { get; set; }              // 0 = ยังไม่ลงทะเบียน, 1 = ยังไม่รับ, 2 = รับแล้ว
    public bool Received => Status == 2;
    public DateTime? ReceivedAt { get; set; }
    }

    public class ReportDataModel
    {
        public List<ReportEventModel> Events { get; set; } = new();
        public List<ReportRowModel> Rows { get; set; } = new();
    }

}