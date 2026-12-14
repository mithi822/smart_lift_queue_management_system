using System.ComponentModel.DataAnnotations;

namespace SmartLiftQueueSystem.Models
{
    public class Lift
    {
        [Key]
        public int LiftId { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; }

        [Required]
        [StringLength(100)]
        public string FloorsServed { get; set; } // e.g. "1,4,7,10"

        [Required]
        public bool IsActive { get; set; } = true;

        public int Capacity { get; set; } = 20;
    }
}