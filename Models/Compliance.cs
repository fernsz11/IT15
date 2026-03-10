using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("Compliance")]
    public class Compliance
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ComplianceID { get; set; }

        [Required(ErrorMessage = "Compliance name is required")]
        [StringLength(200)]
        [Display(Name = "Compliance Name")]
        public string ComplianceName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Regulatory body is required")]
        [StringLength(200)]
        [Display(Name = "Regulatory Body")]
        public string RegulatoryBody { get; set; } = string.Empty;

        [Required(ErrorMessage = "Frequency is required")]
        [Display(Name = "Frequency (Days)")]
        public int FrequencyDays { get; set; }

        [Required]
        [Display(Name = "Mandatory")]
        public bool IsMandatory { get; set; } = true;

        [StringLength(500)]
        public string? Description { get; set; }

        // Soft delete properties
        public bool IsDeleted { get; set; } = false;

        [Display(Name = "Deleted Date")]
        [DataType(DataType.DateTime)]
        public DateTime? DeletedDate { get; set; }

        [Display(Name = "Deleted By")]
        public int? DeletedBy { get; set; }

        [ForeignKey("DeletedBy")]
        public virtual User? DeletedByUser { get; set; }

        // Navigation properties
        public virtual ICollection<Certificate> Certificates { get; set; } = new List<Certificate>();
    }
}
