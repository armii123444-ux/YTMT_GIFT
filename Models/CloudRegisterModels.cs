using System.Text.Json.Serialization;

namespace YTMT_GIFT.Models
{
    // ข้อมูลแต่ละคนจาก GET /YTMTGift/register  → { "eventId": { "EMP_ID": {...} } }
    public class CloudRegisterModel
    {
        [JsonPropertyName("Shift_New")] public string? ShiftNew { get; set; }
        [JsonPropertyName("Status")]    public int? Status { get; set; }
        [JsonPropertyName("updatedAt")] public long UpdatedAt { get; set; }
    }

    // รูปแบบแบน สำหรับส่งเข้า SQL (OPENJSON)
    public class RegisterRowModel
    {
        public int EventId { get; set; }
        public string EmpId { get; set; } = "";
        public string? ShiftNew { get; set; }
        public int? Status { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class SyncRegisterResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public int Total { get; set; }
        public int Inserted { get; set; }
        public int Updated { get; set; }
    }

    public class AnswerRowModel
    {
        public int EventId { get; set; }
        public string EmpId { get; set; } = "";
        public int QuestionNo { get; set; }
        public string? Answer { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class SyncCloudResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public SyncRegisterResult Register { get; set; } = new();
        public SyncRegisterResult Answer { get; set; } = new();
    }

    public class AnswerEventModel
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public DateTime? RecDate { get; set; }
        public int QuestionCount { get; set; }
        public int Registered { get; set; }
        public int Received { get; set; }
    }

    public class AnswerQuestionModel
    {
        public int Id { get; set; }
        public int No { get; set; }
        public string? Text { get; set; }
    }

    public class AnswerQuestionModel_1
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public int QuestionCount { get; set; }
        public int Registered { get; set; }
        public int Received { get; set; }
        public DateTime? RecDate { get; set; }
    }

    public class AnswerEmpRowModel
    {
        public string EmpId { get; set; } = "";
        public string? EmpName { get; set; }
        public string? ShiftNew { get; set; }
        public int Status { get; set; }
        public Dictionary<int, string?> Answers { get; set; } = new();   // key = QUESTION_ID
    }

    public class AnswerDetailModel
    {
        public List<AnswerQuestionModel> Questions { get; set; } = new();
        public List<AnswerEmpRowModel> Rows { get; set; } = new();
        public List<AnswerScheduleModel> Schedules { get; set; } = new();   
        public List<AnswerQuestionModel_1> Questions_1 { get; set; } = new();   

    }

    public class AnswerScheduleModel
    {
        public string? Shift { get; set; }      // DAY / A / B / C
        public string? Date { get; set; }       // yyyy-MM-dd
        public string? StartTime { get; set; }  // HH:mm
        public string? EndTime { get; set; }
    }


}