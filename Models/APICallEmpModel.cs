using System.Text.Json.Serialization;

namespace YTMT_GIFT.Models
{
    public class CloudEmployeeModel
    {
        [JsonPropertyName("employeeId")] public string? EmployeeId { get; set; }
        [JsonPropertyName("name")]       public string? Name { get; set; }
        [JsonPropertyName("shift")]      public string? Shift { get; set; }
        [JsonPropertyName("plant")]      public string? Plant { get; set; }
        [JsonPropertyName("dept")]       public string? Dept { get; set; }
        [JsonPropertyName("status")]     public string? Status { get; set; }
    }

    public class SyncEmployeeResult
    {
         public int Total { get; set; }
        public int Created { get; set; }
        public int Updated { get; set; }
        public int Failed { get; set; }

        public int CloudTotal { get; set; }
        public int Deleted { get; set; }
        public int DeleteFailed { get; set; }
        public string? DeleteSkippedReason { get; set; }

        public List<string> Errors { get; set; } = new();
    }

}