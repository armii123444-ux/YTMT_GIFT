
using System.Text.Json.Serialization;

namespace YTMT_GIFT.Models
{
    public class ShiftModel
    {
        public int? ID { get; set; }
        public string? SHIFT_NAME { get; set; }
        public string? REC_BY { get; set; }
        public DateTime? REC_DATE { get; set; }
        public string? MODIFY_BY { get; set; }
        public DateTime? MODIFY_DATE { get; set; }
        public int? FLAG { get; set; }
    }

    public class MasterModel
    {
        public int? ID { get; set; }
        public string? KEY_STRING { get; set; }
        public string? KEY_VALUE { get; set; }
        public string? REC_BY { get; set; }
        public string? REC_DATE { get; set; }
        public string? UPDATE_BY { get; set; }
        public string? UPDATE_DATE { get; set; }
        public int? FLAG { get; set; }
    }

    public class DataModel
    {
        public int? ID { get; set; }
        public string? EVENT_NAME { get; set; }
        public string? EVENT_NAME_EN { get; set; }
        public string? SCHEDULE_CODE { get; set; }
        public string? EVENT_ADDITIONAL { get; set; }
        public string? KEY_QRCODE { get; set; }
        public string? REC_BY { get; set; }
        public string? REC_DATE { get; set; }
        public string? UPDATE_BY { get; set; }
        public string? UPDATE_DATE { get; set; }
        public string? DELETE_BY { get; set; }
        public string? DELETE_DATE { get; set; }
        public string? UPDATE_NAME { get; set; }
        public string? REC_NAME { get; set; }
    }

    public class EventQuestionModel
    {
        public int? ID { get; set; }
        public int? EVENT_ID { get; set; }
        public string? QUESTION { get; set; }
        public int? SIZE_DIGITS { get; set; }
        public bool? SEQ_QUSETION { get; set; }
        public string? REC_BY { get; set; }
        public string? REC_DATE { get; set; }
        public string? UPDATE_BY { get; set; }
        public string? UPDATE_DATE { get; set; }
        public bool? FLAG { get; set; }
    }

    public class AddActivityModel
    {
         public int? ID { get; set; }                    // ← เพิ่ม: มีค่า = แก้ไข
        public int? PROMISE_QUESTION_ID { get; set; }   // ← เพิ่ม: ID ของคำมั่นสัญญาเดิม
        public string? EVENT_NAME { get; set; }
        public string? EVENT_NAME_EN { get; set; }
        public bool EVENT_ADDITIONAL { get; set; }
        public int? PROMISE_SIZE_DIGITS { get; set; }
        public string? REC_BY { get; set; }
        public List<ScheduleModel> Schedules { get; set; } = new();
        public List<EventQuestionModel> Questions { get; set; } = new();
    }

    public class ScheduleModel
    {
        public int? SHIFT_WORK { get; set; }
        public DateTime? SCHEDULE_DATE { get; set; }

        public string? START_TIME { get; set; }   // "HH:mm"
        public string? END_TIME { get; set; }     // "HH:mm"
    }


    public class CloudScheduleModel
    {
        [JsonPropertyName("event_id")]  public string? EventId { get; set; }
        [JsonPropertyName("shift")]     public string? Shift { get; set; }
        [JsonPropertyName("date")]      public string? Date { get; set; }       // yyyy-MM-dd
        [JsonPropertyName("startTime")] public string? StartTime { get; set; }  // HH:mm
        [JsonPropertyName("endTime")]   public string? EndTime { get; set; }    // HH:mm
    }

    public class PushEventResult
    {
        public bool Success { get; set; }
        public int EventId { get; set; }
        public int EventStatus { get; set; }
        public int ScheduleTotal { get; set; }
        public int ScheduleSuccess { get; set; }
        public List<string> Errors { get; set; } = new();
    }

}