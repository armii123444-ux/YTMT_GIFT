namespace YTMT_GIFT.Models
{
    public class EmployeeModel
    {
        public int? ID { get; set; }
        public string? EMP_ID { get; set; }
        public string? EMP_NAME { get; set; }
        public string? EMP_MONTH { get; set; }
        public string? DEPT { get; set; }
        public string? DEPT_NAME { get; set; }
        public string? SECTION { get; set; }
        public string? PLANT { get; set; }
        public string? PLANT_NAME { get; set; }
        public string? EMP_SHIFT { get; set; }
        public string? SHIFT_NAME { get; set; }
        public bool RESIGN { get; set; }
        public string? REC_BY { get; set; }
        public string? REC_DATE { get; set; }
        public string? MODIFY_BY { get; set; }
        public string? MODIFY_DATE { get; set; }
    }
}