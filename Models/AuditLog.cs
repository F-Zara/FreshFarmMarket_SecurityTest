using System.ComponentModel.DataAnnotations;

namespace FreshFarmMarket.Models
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        public string UserEmail { get; set; }

        public string Activity { get; set; } // e.g., "Login", "Logout", "Failed Login"

        public DateTime TimeStamp { get; set; }
    }
}