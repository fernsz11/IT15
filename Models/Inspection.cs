using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("Inspections")]
    public class Inspection
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int InspectionID { get; set; }

        [Required(ErrorMessage = "Inspection type is required")]
        [StringLength(50)]
        [Display(Name = "Inspection Type")]
        public string InspectionType { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Inspection Date")]
        [DataType(DataType.Date)]
        public DateTime InspectionDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Result is required")]
        [StringLength(50)]
        public string Result { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Findings { get; set; }

        [Display(Name = "Next Inspection Date")]
        [DataType(DataType.Date)]
        public DateTime? NextInspectionDate { get; set; }

        [Required]
        [Display(Name = "Equipment")]
        public int EquipmentID { get; set; }

        [Required]
        [Display(Name = "Inspected By")]
        public int InspectedBy { get; set; }

        // Soft delete properties
        public bool IsDeleted { get; set; } = false;

        [Display(Name = "Deleted Date")]
        [DataType(DataType.DateTime)]
        public DateTime? DeletedDate { get; set; }

        [Display(Name = "Deleted By")]
        public int? DeletedBy { get; set; }

        // Navigation properties
        [ForeignKey("EquipmentID")]
        public virtual Equipment? Equipment { get; set; }

        [ForeignKey("InspectedBy")]
        public virtual User? Inspector { get; set; }

        [ForeignKey("DeletedBy")]
        public virtual User? DeletedByUser { get; set; }
    }
}
