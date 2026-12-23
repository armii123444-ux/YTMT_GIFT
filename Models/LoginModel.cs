using System.Collections.Generic;
using System.Text.Json.Serialization;
namespace YTMT_GIFT.Models
{
    public class LoginModel
    {
        public int? ID { get; set; } //id 
        public string? BLD_EMP_NO { get; set; } //employee number in oracle
        public string? BLD_NM { get; set; } //employee name in oracle
        public string? BLD_EMP_ID { get; set; } //employee id
        public string? DEPT { get; set; }   //department
        public string? PLANT { get; set; } //plant
        public string? PLAN_NAME { get; set; } //plan name
        public int? GROUP_ID { get; set; } //Group ID
        public string? EXPIRE_DATE { get; set; } //expire date
        public string? EXPIRE_DATE_UP { get; set; } //expire date up
        public string? EXPIRE_SEND { get; set; } //expire send
        public string? EXPIRE_DATE_SEND { get; set; } //expire date send
        public int? ROLES { get; set; } //expire date send
    }

    public class LoginRequest
    {
        public string users { get; set; } = string.Empty;
        public string password { get; set; } = string.Empty;
    }

        public  class AdUserInfo
        {
            public string UserId { get; init; } = "";
            public string Name { get; init; } = "";
            public string Mail { get; init; } = "";
            public string Phone { get; init; } = "";
        }

    public class CloudStaffModel
    {
        [JsonPropertyName("email")]   public string Email { get; set; } = "";
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("name")]    public string Name { get; set; } = "";
    }

    public class SyncStaffResult
    {
        public int Total { get; set; }
        public int Created { get; set; }
        public int Updated { get; set; }
        public int Deleted { get; set; }
        public int Failed { get; set; }
        public List<string> Errors { get; set; } = new();
    }
}