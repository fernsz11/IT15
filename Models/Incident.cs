using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("Incidents")]
    public class Incident
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IncidentID { get; set; }

        [Required]
        [Display(Name = "Incident Date")]
        [DataType(DataType.DateTime)]
        public DateTime IncidentDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Description is required")]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Severity is required")]
        [StringLength(20)]
        public string Severity { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Open";

        [Required]
        [Display(Name = "Location")]
        public int LocationID { get; set; }

        [Display(Name = "Equipment")]
        public int? EquipmentID { get; set; }

        [Required]
        [Display(Name = "Reported By")]
        public int ReportedBy { get; set; }

        // Soft delete properties
        public bool IsDeleted { get; set; } = false;

        [Display(Name = "Deleted Date")]
        [DataType(DataType.DateTime)]
        public DateTime? DeletedDate { get; set; }

        [Display(Name = "Deleted By")]
        public int? DeletedBy { get; set; }

        // Navigation properties
        [ForeignKey("LocationID")]
        public virtual Location? Location { get; set; }

        [ForeignKey("EquipmentID")]
        public virtual Equipment? Equipment { get; set; }

        [ForeignKey("ReportedBy")]
        public virtual User? Reporter { get; set; }

        [ForeignKey("DeletedBy")]
        public virtual User? DeletedByUser { get; set; }
    }
}
