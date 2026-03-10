using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("Maintenance")]
    public class Maintenance
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int MaintenanceID { get; set; }

        [Required(ErrorMessage = "Maintenance type is required")]
        [StringLength(50)]
        [Display(Name = "Maintenance Type")]
        public string MaintenanceType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required")]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Scheduled date is required")]
        [Display(Name = "Scheduled Date")]
        [DataType(DataType.Date)]
        public DateTime ScheduledDate { get; set; }

        [Display(Name = "Completed Date")]
        [DataType(DataType.Date)]
        public DateTime? CompletedDate { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Scheduled";

        [Required]
        [Display(Name = "Equipment")]
        public int EquipmentID { get; set; }

        [Display(Name = "Assigned To")]
        public int? AssignedTo { get; set; }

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

        [ForeignKey("AssignedTo")]
        public virtual User? AssignedUser { get; set; }

        [ForeignKey("DeletedBy")]
        public virtual User? DeletedByUser { get; set; }
    }
}
