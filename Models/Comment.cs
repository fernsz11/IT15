using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IT15_HotelSafe.Models
{
    [Table("Comments")]
    public class Comment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CommentID { get; set; }

        [Required]
        [StringLength(50)]
        public string EntityType { get; set; } = string.Empty; // "Maintenance", "Incident", "Equipment"

        [Required]
        public int EntityID { get; set; }

        [Required(ErrorMessage = "Comment text is required")]
        [StringLength(1000)]
        public string Text { get; set; } = string.Empty;

        [Required]
        public int AuthorID { get; set; }

        [Required]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Navigation
        [ForeignKey("AuthorID")]
        public virtual User? Author { get; set; }
    }
}
