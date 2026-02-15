using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FreshFarmMarket.Models
{
    public class PasswordHistory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } // Links to the User

        [Required]
        public string PasswordHash { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}