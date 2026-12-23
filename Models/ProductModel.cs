using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace YTMT_GIFT.Models
{
    public class ProductModel:DbContext
    {
        public ProductModel(DbContextOptions<ProductModel> options) : base(options) { }
        public DbSet<PRO_REPORT_DAILY_PRO_REPORT_IMG> PRO_REPORT_DAILY_PRO_REPORT_IMG { get; set; } = null!;
        public DbSet<PRO_REPORT_DAILY_MIXING_COMPD> PRO_REPORT_DAILY_MIXING_COMPD { get; set; } = null!;
        public DbSet<PRO_REPORT_DAILY_MIXING> PRO_REPORT_DAILY_MIXING { get; set; } = null!;
        public DbSet<PRO_REPORT_DAILY_MANPOWER> PRO_REPORT_DAILY_MANPOWER { get; set; } = null!;
        public DbSet<PRO_REPORT_DAILY_PRO_REPORT> PRO_REPORT_DAILY_PRO_REPORT { get; set; } = null!;
        public DbSet<PRO_REPORT_STAFF_USER> PRO_REPORT_STAFF_USER { get; set; } = null!;
        public DbSet<PRO_REPORT_MIXING_STOP_PLAN> PRO_REPORT_MIXING_STOP_PLAN { get; set; } = null!;
        public DbSet<PRO_REPORT_CURE_ID_SERIAL_IP> PRO_REPORT_CURE_ID_SERIAL_IP { get; set; } = null!;
        public DbSet<PRO_REPORT_TBM_DW_BSR_LABEL_PRINT> PRO_REPORT_TBM_DW_BSR_LABEL_PRINT { get; set; } = null!;
        public DbSet<PRO_REPORT_TBM_DW_BSR_LABEL_PRINT_SETTING> PRO_REPORT_TBM_DW_BSR_LABEL_PRINT_SETTING { get; set; } = null!;
        public DbSet<PRO_REPORT_OPERATOR_CARD_REPORT> PRO_REPORT_OPERATOR_CARD_REPORT { get; set; } = null!;
        public DbSet<PRO_REPORT_CURE_FIN_MASTER_TIRE_SPEC> PRO_REPORT_CURE_FIN_MASTER_TIRE_SPEC { get; set; } = null!;



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PRO_REPORT_CURE_FIN_MASTER_TIRE_SPEC>().ToTable("PRO_REPORT_CURE_FIN_MASTER_TIRE_SPEC");
            modelBuilder.Entity<PRO_REPORT_TBM_DW_BSR_LABEL_PRINT_SETTING>().ToTable("PRO_REPORT_TBM_DW_BSR_LABEL_PRINT_SETTING");
            modelBuilder.Entity<PRO_REPORT_TBM_DW_BSR_LABEL_PRINT>().ToTable("PRO_REPORT_TBM_DW_BSR_LABEL_PRINT");
            modelBuilder.Entity<PRO_REPORT_CURE_ID_SERIAL_IP>().ToTable("PRO_REPORT_CURE_ID_SERIAL_IP");
            modelBuilder.Entity<PRO_REPORT_DAILY_PRO_REPORT_IMG>().ToTable("PRO_REPORT_DAILY_PRO_REPORT_IMG");
            modelBuilder.Entity<PRO_REPORT_DAILY_MIXING_COMPD>().ToTable("PRO_REPORT_DAILY_MIXING_COMPD");
            modelBuilder.Entity<PRO_REPORT_DAILY_MIXING>().ToTable("PRO_REPORT_DAILY_MIXING");
            modelBuilder.Entity<PRO_REPORT_DAILY_MANPOWER>().ToTable("PRO_REPORT_DAILY_MANPOWER");
            modelBuilder.Entity<PRO_REPORT_DAILY_PRO_REPORT>().ToTable("PRO_REPORT_DAILY_PRO_REPORT");
            modelBuilder.Entity<PRO_REPORT_STAFF_USER>().ToTable("PRO_REPORT_STAFF_USER");
            modelBuilder.Entity<PRO_REPORT_MIXING_STOP_PLAN>().ToTable("PRO_REPORT_MIXING_STOP_PLAN");
            modelBuilder.Entity<PRO_REPORT_OPERATOR_CARD_REPORT>().ToTable("PRO_REPORT_OPERATOR_CARD_REPORT");
        }

    }


    public class PRO_REPORT_OPERATOR_CARD_REPORT
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }
        public int REPT_TYPE { get; set; }
        public int OPERATOR_ID { get; set; }
        public string? REASON { get; set; }
        public string? REASON2 { get; set; }
        public int REC_BY { get; set; }
        public DateTime REC_DATE { get; set; }
        public int APPROVE_STATE { get; set; }
        public int? APPROVE_BY { get; set; }
        public DateTime? APPROVE_DATE { get; set; }
        public int PRINT_STATUS { get; set; }
        public int? PRINT_BY { get; set; }
        public DateTime? PRINT_DATE { get; set; }
        public int EXPIRE_STATUS { get; set; }
        public DateTime? EXPIRE_DATE { get; set; }
        public int? MODIFY_BY { get; set; }
        public DateTime? MODIFY_DATE { get; set; }
    }

    public class PRO_REPORT_TBM_DW_BSR_LABEL_PRINT
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }
        [Required]
        [MaxLength(50)]
        public string LABEL_TYPE { get; set; } = null!;
        [Required]
        public int DRUM_INC { get; set; }
        [Required]
        public int DRUM_SPEC { get; set; }
        [Required]
        [MaxLength(100)]
        public string DRUM_QR { get; set; } = null!;
        [MaxLength(100)]
        public string? IP_ADDRESS { get; set; }
        [Required]
        [Column(TypeName = "int")]
        public int PLANT { get; set; } = 0;
        public string? PRINT_RESULT { get; set; }
        public string? REMARK { get; set; }
        [Required]
        [MaxLength(100)]
        public string REC_BY_COM_NAME { get; set; } = null!;
        [Required]
        [MaxLength(100)]
        public string REC_BY_IP { get; set; } = null!;
        [Required]
        public int REC_BY { get; set; }
        [Required]
        public DateTime REC_DATE { get; set; }
        public int? MODIFY_BY { get; set; }
        public DateTime? MODIFY_DATE { get; set; }
    }

    public class PRO_REPORT_TBM_DW_BSR_LABEL_PRINT_SETTING
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }

        [MaxLength(255)]
        public string? IP_ADDRESS { get; set; }

        [Required]
        public int PLANT { get; set; } = 0;

        [Required]
        public int TXT_MARGIN_LEFT1 { get; set; } = 0;

        [Required]
        public int TXT_MARGIN_LEFT2 { get; set; } = 0;

        [Required]
        public int QR_MARGIN_LEFT1 { get; set; } = 0;

        [Required]
        public int QR_MARGIN_LEFT2 { get; set; } = 0;

        [Required]
        public int TXT_MARGIN_BOTTOM1 { get; set; } = 0;

        [Required]
        public int TXT_MARGIN_BOTTOM2 { get; set; } = 0;

        [Required]
        public int QR_MARGIN_BOTTOM1 { get; set; } = 0;

        [Required]
        public int QR_MARGIN_BOTTOM2 { get; set; } = 0;

        [Required]
        public int REC_BY { get; set; }

        [Required]
        public DateTime REC_DATE { get; set; }

        public int? MODIFY_BY { get; set; }

        public DateTime? MODIFY_DATE { get; set; }
    }

    public class PRO_REPORT_CURE_ID_SERIAL_IP
    {
        [Key]
        public Int32 ID { get; set; }
        public int PLANT { get; set; }
        public string IP_ADDRESS { get; set; }
        public string? REMARK { get; set; }
        public int REC_BY { get; set; }
        public System.DateTime REC_DATE { get; set; }
        public Nullable<int> MODIFY_BY { get; set; }
        public Nullable<System.DateTime> MODIFY_DATE { get; set; }
    }

    public class PRO_REPORT_DAILY_PRO_REPORT_IMG
    {
        [Key]
        public Int32 ID { get; set; }
        public String? RAN_KEY { get; set; }
        public Int32 REPORT_ID { get; set; }
        public String? IMAGE_PATH { get; set; }
        public Int32 REC_BY { get; set; }
        public DateTime REC_DATE { get; set; }
        public Int32? MODIFY_BY { get; set; }
        public DateTime? MODIFY_DATE { get; set; }
    }

    public class PRO_REPORT_DAILY_MIXING_COMPD
    {
        [Key]
        public Int32 ID { get; set; }
        public Nullable<DateTime> PRODUCT_DATE { get; set; }
        public Nullable<Int32> PLAN_MIX { get; set; }
        public Nullable<Int32> ACTUAL { get; set; }
        public Nullable<Int32> MC_TYPE { get; set; }
        public Nullable<Int32> PLANT { get; set; }
        public Int32 REC_BY { get; set; }
        public DateTime REC_DATE { get; set; }
        public Nullable<Int32> MODIFY_BY { get; set; }
        public Nullable<DateTime> MODIFY_DATE { get; set; }
        public Nullable<Int32> DEL_STATE { get; set; }
        public Nullable<Int32> DEL_BY { get; set; }
        public Nullable<DateTime> DEL_DATE { get; set; }

    }

    public class PRO_REPORT_DAILY_MIXING
    {
        [Key]
        public Int32 ID { get; set; }
        public Nullable<DateTime> PRODUCT_DATE { get; set; }
        public String? MC_NO { get; set; }
        public Nullable<Int32> PLAN_MIX { get; set; }
        public Nullable<Int32> ACTUAL { get; set; }
        public Nullable<Int32> MC_TYPE { get; set; }
        public Nullable<Int32> PLANT { get; set; }
        public String? REMARK { get; set; }
        public Int32 REC_BY { get; set; }
        public DateTime REC_DATE { get; set; }
        public Nullable<Int32> MODIFY_BY { get; set; }
        public Nullable<DateTime> MODIFY_DATE { get; set; }
        public Nullable<Int32> DEL_STATE { get; set; }
        public Nullable<Int32> DEL_BY { get; set; }
        public Nullable<DateTime> DEL_DATE { get; set; }

    }

    public class PRO_REPORT_DAILY_MANPOWER
    {
        [Key]
        public Int32 ID { get; set; }
        public Nullable<DateTime> PRODUCT_DATE { get; set; }
        public Nullable<Int32> BUDGET_MANPOWER { get; set; }
        public Nullable<Int32> OVER_TM_MANPOWER { get; set; }
        public Nullable<Int32> ACTUAL { get; set; }
        public String? REMARK { get; set; }
        public String? SHIFT { get; set; }
        public Nullable<Int32> PLANT { get; set; }
        public Nullable<Int32> DEPT { get; set; }
        public Int32 REC_BY { get; set; }
        public DateTime REC_DATE { get; set; }
        public Nullable<Int32> MODIFY_BY { get; set; }
        public Nullable<DateTime> MODIFY_DATE { get; set; }
        public Nullable<Int32> DEL_STATE { get; set; }
        public Nullable<Int32> DEL_BY { get; set; }
        public Nullable<DateTime> DEL_DATE { get; set; }

    }

    public class PRO_REPORT_DAILY_PRO_REPORT
    {
        [Key]
        //[DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Int32 ID { get; set; }
        public String? RAN_KEY { get; set; }
        public Nullable<DateTime> PRODUCT_DATE { get; set; }
        public TimeSpan? STR_TM { get; set; }
        public TimeSpan? END_TM { get; set; }
        public String? PRO_TROUBLE { get; set; }
        public String? DETAIL { get; set; }
        public String? ACTION { get; set; }
        public Nullable<DateTime> DUE_DATE { get; set; }
        public Nullable<Int32> STATUS { get; set; }
        public Nullable<Int32> WIP { get; set; }
        public Nullable<Int32> PLANT { get; set; }
        public Nullable<Int32> DEPT { get; set; }
        public Int32 REC_BY { get; set; }
        public DateTime REC_DATE { get; set; }
        public Nullable<Int32> MODIFY_BY { get; set; }
        public Nullable<DateTime> MODIFY_DATE { get; set; }
        public Nullable<Int32> DEL_STATE { get; set; }
        public Nullable<Int32> DEL_BY { get; set; }
        public Nullable<DateTime> DEL_DATE { get; set; }
        public Nullable<Int32> CHANGE_POINT { get; set; } = 0;
        public Nullable<Int32> CHANGE_POINT4M { get; set; }

        public String? BEFORE_DETAIL { get; set; }
        public String? BEFORE_PIC { get; set; }
        public String? BEFORE_DUE { get; set; }

        public String? DURING_DETAIL { get; set; }
        public String? DURING_PIC { get; set; }
        public String? DURING_DUE { get; set; }

        public String? AFTER_DETAIL { get; set; }
        public String? AFTER_PIC { get; set; }
        public String? AFTER_DUE { get; set; }
        public Nullable<Int32> CHANGE_POINT_BY { get; set; }
        public Nullable<DateTime> CHANGE_POINT_DATE { get; set; }

    }


    public class PRO_REPORT_STAFF_USER
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Int32 ID { get; set; }
        [Required]
        [MaxLength(100)]
        public string USERNAME { get; set; }
        [MaxLength(100)]
        public string? PASSWORD { get; set; }
        [MaxLength(200)]
        public string? NAME { get; set; }
        [MaxLength(200)]
        public string? E_MAIL { get; set; }
        public int? DEPT { get; set; }
        [Required]
        public int STAFF_GROUP { get; set; }
        [Required]
        public int REC_BY { get; set; }
        [Required]
        public DateTime REC_DATE { get; set; }
        public int? MODIFY_BY { get; set; }
        public DateTime? MODIFY_DATE { get; set; }
        [Required]
        [Column(TypeName = "int")]
        public int DEL_STATE { get; set; } = 0;
        public DateTime? LOGON_DATE { get; set; }
        [Required]
        [Column(TypeName = "int")]
        public int LOGON_CNT { get; set; } = 0;
    }

    public class PRO_REPORT_MIXING_STOP_PLAN
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }

        [Required]
        public DateTime PLAN_DATE { get; set; }

        [Required]
        [MaxLength(50)]
        public string MC_NO { get; set; } = null!;

        [Required]
        public TimeSpan STR_TM { get; set; }

        [Required]
        public TimeSpan END_TM { get; set; }

        public int? MC_TYPE { get; set; }
        public int? PLANT { get; set; }
        public string? REMARK { get; set; }
        [Required]
        public int REC_BY { get; set; }
        [Required]
        public DateTime REC_DATE { get; set; }
        public int? MODIFY_BY { get; set; }
        public DateTime? MODIFY_DATE { get; set; }
        [Required]
        [Column(TypeName = "int")]
        public int DEL_STATE { get; set; } = 0;
        public int? DEL_BY { get; set; }
        public DateTime? DEL_DATE { get; set; }
    }


    public class PRO_REPORT_CURE_FIN_MASTER_TIRE_SPEC
    {
        [Key]
        public Int32 ID { get; set; }
        public String? ART_NO { get; set; }
        public String? QR_CODE { get; set; }
        public String? MC_NO { get; set; }
        public Int32? PLANT { get; set; }
        public Double RFV_SPEC { get; set; } = 0;
        public Double RFV_LOWER { get; set; } = 0;
        public Double RFV_UPPER { get; set; } = 0;
        public Double LFV_SPEC { get; set; } = 0;
        public Double LFV_LOWER { get; set; } = 0;
        public Double LFV_UPPER { get; set; } = 0;
        public Double CON_SPEC { get; set; } = 0;
        public Double CON_LOWER { get; set; } = 0;
        public Double CON_UPPER { get; set; } = 0;
        public Double BPS_SS_SPEC { get; set; } = 0;
        public Double BPS_SS_LOWER { get; set; } = 0;
        public Double BPS_SS_UPPER { get; set; } = 0;
        public Double BPS_OSS_SPEC { get; set; } = 0;
        public Double BPS_OSS_LOWER { get; set; } = 0;
        public Double BPS_OSS_UPPER { get; set; } = 0;
        public Double RRO_SPEC { get; set; } = 0;
        public Double RRO_LOWER { get; set; } = 0;
        public Double RRO_UPPER { get; set; } = 0;
        public Double OD_SPEC { get; set; } = 0;
        public Double OD_LOWER { get; set; } = 0;
        public Double OD_UPPER { get; set; } = 0;
        public String? REMARK { get; set; }
        public Int32? REC_BY { get; set; }
        public DateTime? REC_DATE { get; set; }
        public Int32? MODIFY_BY { get; set; }
        public DateTime? MODIFY_DATE { get; set; }
        public Int32 DEL_STATE { get; set; } = 0;
        public Int32? DEL_BY { get; set; }
        public DateTime? DEL_DATE { get; set; }
    }

    public class ActionModel
    {
        public string? Plant { get; set; }
        public string? Issue1 { get; set; }
        public string? Issue2 { get; set; }
        public string? Issue3 { get; set; }
        public string? Review { get; set; }
        public string? Approve { get; set; }

        [JsonPropertyName("rec_by")] // ใช้ตัวนี้แมปกรณีชื่อใน JS ไม่ตรงกับ C# (เช่น rec_by กับ RecBy)
        public string? RecBy { get; set; }
    }

}
