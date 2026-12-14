using System.ComponentModel.DataAnnotations;

namespace SmartLiftQueueSystem.Models
{
    public class GuardCode
    {
        [Key]
        public int GuardCodeId { get; set; }

        [Required]
        [StringLength(20)]
        public string Code { get; set; }

        [Required]
        public bool IsUsed { get; set; } = false;

        public DateTime GeneratedAt { get; set; } = DateTime.Now;

        public DateTime? UsedAt { get; set; }
    }
}