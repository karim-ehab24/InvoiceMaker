using System.ComponentModel.DataAnnotations;

namespace InvoiceMaker.Models;

public sealed class AccountForm : IValidatableObject
{
    public const int MinPasswordLength = 8;

    public bool IsNewAccount { get; set; }

    [Required(ErrorMessage = "Enter your email.")]
    [EmailAddress(ErrorMessage = "Enter a valid email, such as name@example.com.")]
    [MaxLength(254, ErrorMessage = "Use 254 characters or fewer.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Enter your password.")]
    [MaxLength(128, ErrorMessage = "Use 128 characters or fewer.")]
    public string? Password { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsNewAccount && Password!.Length < MinPasswordLength)
        {
            yield return new ValidationResult(
                $"Use at least {MinPasswordLength} characters.", [nameof(Password)]);
        }
    }
}
