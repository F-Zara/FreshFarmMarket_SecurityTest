using System.ComponentModel.DataAnnotations;

namespace FreshFarmMarket.ViewModels
{
    public class Verify2FAViewModel
    {
        [Required]
        public string Email { get; set; }

        [Required]
        [Display(Name = "OTP Code")]
        public string Code { get; set; }
    }
}