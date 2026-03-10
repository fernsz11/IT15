using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("Locations")]
    public class Location
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LocationID { get; set; }

        [Required(ErrorMessage = "Location name is required")]
        [StringLength(100)]
        [Display(Name = "Location Name")]
        public string LocationName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Location type is required")]
        [StringLength(50)]
        [Display(Name = "Location Type")]
        public string LocationType { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Building { get; set; }

        [Display(Name = "Floor")]
        public int? Floor { get; set; }

        [StringLength(255)]
        public string? Description { get; set; }

        // Navigation properties
        public virtual ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
        public virtual ICollection<Incident> Incidents { get; set; } = new List<Incident>();
    }
}
