using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;


namespace SmartLiftQueueSystem.Models
{
    public class Guard
    {
        [Key]
        public int GuardId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; }

        [ValidateNever]
        [StringLength(100)]
        public string PasswordHash { get; set; }
    }
}