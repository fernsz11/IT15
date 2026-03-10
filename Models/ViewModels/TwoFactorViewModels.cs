using System.ComponentModel.DataAnnotations;

namespace IT15_HotelSafe.Models.ViewModels
{
    public class TwoFactorVerifyViewModel
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }

        [Required(ErrorMessage = "Verification code is required")]
        [StringLength(10)]
        [Display(Name = "Authenticator Code")]
        public string Code { get; set; } = string.Empty;

        public bool UseRecoveryCode { get; set; } = false;
    }

    public class TwoFactorSettingsViewModel
    {
        public bool IsEnabled { get; set; }
        public string? QrCodeUri { get; set; }
        public string? Secret { get; set; }
        public List<string>? RecoveryCodes { get; set; }
        public bool ShowSetup { get; set; } = false;
        public bool ShowRecoveryCodes { get; set; } = false;

        [StringLength(10)]
        [Display(Name = "Verification Code")]
        public string? VerifyCode { get; set; }
    }
}
