using System.ComponentModel.DataAnnotations;

namespace FreshFarmMarket.Models
{
    public class ApplicationUser
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; }

        [Required]
        public string CreditCardNo { get; set; }

        [Required]
        public string Gender { get; set; }

        [Required]
        public string MobileNo { get; set; }

        [Required]
        public string DeliveryAddress { get; set; }

        [Required]
        [DataType(DataType.EmailAddress)]
        public string Email { get; set; }

        [Required]
        public string PasswordHash { get; set; }

        public string PhotoPath { get; set; }

        public string AboutMe { get; set; }

        // LOCKOUT REQUIREMENT
        public int FailedLoginAttempts { get; set; } = 0;

        public DateTime? LockoutEnd { get; set; }

        // PASSWORD AGE REQUIREMENT
        public DateTime LastPasswordChangedDate { get; set; } = DateTime.MinValue;

        public string? CurrentSessionId { get; set; }

        public string? TwoFactorCode { get; set; }
        public DateTime? TwoFactorExpiry { get; set; }
    }
}