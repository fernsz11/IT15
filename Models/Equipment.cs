using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("Equipment")]
    public class Equipment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int EquipmentID { get; set; }

        [Required(ErrorMessage = "Equipment name is required")]
        [StringLength(100)]
        [Display(Name = "Equipment Name")]
        public string EquipmentName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Category is required")]
        [StringLength(50)]
        public string Category { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Serial Number")]
        public string? SerialNumber { get; set; }

        [Display(Name = "Purchase Date")]
        [DataType(DataType.Date)]
        public DateTime? PurchaseDate { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Active";

        [StringLength(50)]
        public string? Condition { get; set; }

        [Display(Name = "Location")]
        public int? LocationID { get; set; }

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

        [ForeignKey("DeletedBy")]
        public virtual User? DeletedByUser { get; set; }
        public virtual ICollection<Maintenance> Maintenance { get; set; } = new List<Maintenance>();
        public virtual SafetyEquipment? SafetyEquipment { get; set; }
        public virtual ICollection<Inspection> Inspections { get; set; } = new List<Inspection>();
        public virtual ICollection<Incident> Incidents { get; set; } = new List<Incident>();
    }
}
