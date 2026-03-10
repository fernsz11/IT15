using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("EquipmentPriceRanges")]
    public class EquipmentPriceRange
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Display(Name = "Price Range ID")]
        public int PriceRangeID { get; set; }

        [Required(ErrorMessage = "Category is required")]
        [StringLength(50)]
        [Display(Name = "Category")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Equipment type is required")]
        [StringLength(100)]
        [Display(Name = "Equipment Type")]
        public string EquipmentType { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Brand")]
        public string? Brand { get; set; }

        [Required(ErrorMessage = "Minimum price is required")]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue, ErrorMessage = "Minimum price must be >= 0")]
        [Display(Name = "Min Price")]
        [DisplayFormat(DataFormatString = "{0:N2}")]
        public decimal MinPrice { get; set; }

        [Required(ErrorMessage = "Maximum price is required")]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue, ErrorMessage = "Maximum price must be >= 0")]
        [Display(Name = "Max Price")]
        [DisplayFormat(DataFormatString = "{0:N2}")]
        public decimal MaxPrice { get; set; }

        [Required]
        [StringLength(10)]
        [Display(Name = "Currency")]
        public string Currency { get; set; } = "PHP";

        [Required]
        [StringLength(20)]
        [Display(Name = "Condition")]
        public string Condition { get; set; } = "New";

        [StringLength(200)]
        [Display(Name = "Source")]
        public string? Source { get; set; }

        [StringLength(500)]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }

        [Required]
        [Display(Name = "Last Updated")]
        [DataType(DataType.DateTime)]
        public DateTime LastUpdated { get; set; } = DateTime.Now;

        [Display(Name = "Updated By")]
        public int? UpdatedBy { get; set; }

        [Required]
        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        // Navigation property
        [ForeignKey("UpdatedBy")]
        public virtual User? UpdatedByUser { get; set; }

        // Valid categories
        public static readonly string[] ValidCategories =
        {
            "FF&E", "Kitchen Equipment", "HVAC", "Safety Equipment", "Housekeeping Equipment", "Other"
        };

        // Valid conditions
        public static readonly string[] ValidConditions = { "New", "Refurbished", "Used" };
    }
}
