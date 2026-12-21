using System.ComponentModel.DataAnnotations;

namespace PaymentsService.Application.DTOs;

public sealed class DepositRequest : IValidatableObject
{
    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Amount { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Amount != decimal.Round(Amount, 2))
        {
            yield return new ValidationResult(
                "Amount must have at most 2 decimal places.",
                [nameof(Amount)]);
        }
    }
}
