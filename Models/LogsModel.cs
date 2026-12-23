namespace YTMT_GIFT.Models
{
    public class LogsModel
    {
        public int Id { get; set; }
        public string? Header { get; set; }
        public string? Action { get; set; }
        public string? Detail { get; set; }
        public string? Link { get; set; }
        public string? RecBy { get; set; }
        public string? RecByName { get; set; }
        public string? RecDate { get; set; }   // "yyyy-MM-dd HH:mm:ss"
        public string Level { get; set; } = "INFO";
    }
}