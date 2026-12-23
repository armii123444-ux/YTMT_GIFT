namespace YTMT_GIFT.Models
{
    public class ActivityDetailDto
    {
        public int Id { get; set; }
        public string EventName { get; set; } = "";
        public bool EventAdditional { get; set; }
        public ActivityQuestionDto? Promise { get; set; }
        public List<ActivityScheduleDto> Schedules { get; set; } = new();
        public List<ActivityQuestionDto> Questions { get; set; } = new();
    }

    public class ActivityScheduleDto
    {
        public int ShiftWork { get; set; }
        public string ScheduleDate { get; set; } = "";   // yyyy-MM-dd
        public string StartTime { get; set; } = "";      // HH:mm
        public string EndTime { get; set; } = "";
    }

    public class ActivityQuestionDto
    {
        public int Id { get; set; }
        public string Question { get; set; } = "";
        public int SizeDigits { get; set; }
        public bool Required { get; set; }
        public int QuestionNo { get; set; }
    }
}