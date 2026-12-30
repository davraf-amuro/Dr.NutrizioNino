using Dr.NutrizioNino.Models.Dto.Auth;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Pesata rapida: peso obbligatorio e plausibile.</summary>
public class AddWeightRequestValidator : IValidator<AddWeightRequest>
{
    private const decimal MinWeightKg = 20m;
    private const decimal MaxWeightKg = 400m;

    public ValidationResult Validate(AddWeightRequest input) =>
        input.WeightKg is >= MinWeightKg and <= MaxWeightKg
            ? ValidationResult.Success()
            : ValidationResult.Failure(new Dictionary<string, string[]>
            {
                ["weightKg"] = [$"Il peso deve essere compreso tra {MinWeightKg:0} e {MaxWeightKg:0} kg."]
            });
}
