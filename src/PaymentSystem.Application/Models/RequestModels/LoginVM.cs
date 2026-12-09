using System.ComponentModel.DataAnnotations;

namespace PaymentSystem.Application.Models.RequestModels;

public class LoginVM
{
    /// <example>user1@test.com</example>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <example>User1@123</example>
    [Required]
    public string Password { get; set; } = string.Empty;
}
