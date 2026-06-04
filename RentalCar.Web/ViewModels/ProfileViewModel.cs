using System.ComponentModel.DataAnnotations;

namespace RentalCar.ViewModels
{
    public class ProfileViewModel
    {
        [Required]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Kullanıcı adı")]
        public string? UserName { get; set; }

        [Display(Name = "Biyografi")]
        public string? Bio { get; set; }

        public string? ProfileImageUrl { get; set; }
    }
}
