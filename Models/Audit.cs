using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("Audit")]
    public class Audit
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AuditID { get; set; }

        [Required(ErrorMessage = "Audit type is required")]
        [StringLength(100)]
        [Display(Name = "Audit Type")]
        public string AuditType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Audit date is required")]
        [Display(Name = "Audit Date")]
        [DataType(DataType.Date)]
        public DateTime AuditDate { get; set; }

        [Required(ErrorMessage = "Scope is required")]
        [StringLength(500)]
        public string Scope { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Findings { get; set; }

        [StringLength(20)]
        public string? Severity { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Scheduled";

        [Required]
        [Display(Name = "Auditor")]
        public int AuditorID { get; set; }

        // Soft delete properties
        public bool IsDeleted { get; set; } = false;

        [Display(Name = "Deleted Date")]
        [DataType(DataType.DateTime)]
        public DateTime? DeletedDate { get; set; }

        [Display(Name = "Deleted By")]
        public int? DeletedBy { get; set; }

        // Navigation properties
        [ForeignKey("AuditorID")]
        public virtual User? Auditor { get; set; }

        [ForeignKey("DeletedBy")]
        public virtual User? DeletedByUser { get; set; }
    }
}
