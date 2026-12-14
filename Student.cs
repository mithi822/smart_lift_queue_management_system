using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace SmartLiftQueueSystem.Models
{
    public class Student
    {
        [Key]
        public int StudentId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; }

        [Required]
        [StringLength(50)]
        public string StudentIdNumber { get; set; } // University ID, e.g. "2021-1-60-001"

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; }

        [ValidateNever]
        [StringLength(100)]
        public string PasswordHash { get; set; }
    }
}