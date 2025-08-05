using System;
using System.ComponentModel.DataAnnotations;

namespace Student_Login.Models
{
    public class Student
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string FirstName { get; set; }

        [Required]
        public string LastName { get; set; }

        [Required]
        public string Class { get; set; }

        [Required]
        public string Branch { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime DOB { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        public bool IsEmailVerified { get; set; } = false;

        [MaxLength(100)]
        public string? EmailVerificationToken { get; set; }

        [MaxLength(100)]
        public string? PasswordResetToken { get; set; }
        public DateTime? TokenExpiryTime { get; set; }


    }
}
