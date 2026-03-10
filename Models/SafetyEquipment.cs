using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("Safety_Equipment")]
    public class SafetyEquipment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SafetyEquipmentID { get; set; }

        [Required]
        [Display(Name = "Equipment")]
        public int EquipmentID { get; set; }

        [Required(ErrorMessage = "Type name is required")]
        [StringLength(100)]
        [Display(Name = "Type")]
        public string TypeName { get; set; } = string.Empty;

        [Display(Name = "Expiry Date")]
        [DataType(DataType.Date)]
        public DateTime? ExpiryDate { get; set; }

        [Display(Name = "Last Inspection Date")]
        [DataType(DataType.Date)]
        public DateTime? LastInspectionDate { get; set; }

        [Required(ErrorMessage = "Next inspection date is required")]
        [Display(Name = "Next Inspection Date")]
        [DataType(DataType.Date)]
        public DateTime NextInspectionDate { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Active";

        // Navigation properties
        [ForeignKey("EquipmentID")]
        public virtual Equipment? Equipment { get; set; }
    }
}
