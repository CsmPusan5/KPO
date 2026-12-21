using System.ComponentModel.DataAnnotations;

namespace OrdersService.Api.Dtos;

public sealed class CreateOrderRequest : IValidatableObject
{
    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(1024, MinimumLength = 1)]
    public string Description { get; set; } = default!;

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
