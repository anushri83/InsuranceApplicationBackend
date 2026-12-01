using System.ComponentModel.DataAnnotations;

namespace Insurance.Application.DTOs.UserDTO
{
    public class VerifyResetOtpDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, RegularExpression("^[0-9]{6}$")]
        public string OTP { get; set; } = string.Empty;
    }
}
