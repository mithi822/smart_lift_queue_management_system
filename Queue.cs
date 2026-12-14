using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartLiftQueueSystem.Models
{
    public class Queue
    {
        [Key]
        public int QueueId { get; set; }

        [Required]
        public int StudentId { get; set; }

        [ForeignKey("StudentId")]
        public Student Student { get; set; }

        [Required]
        public int DestinationFloor { get; set; }

        [Required]
        public int LiftId { get; set; }

        [ForeignKey("LiftId")]
        public Lift Lift { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Waiting"; // Waiting, Boarding, Completed, Cancelled, Expired

        public DateTime JoinedAt { get; set; } = DateTime.Now;
    }
}