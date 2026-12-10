using Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;
using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida il corpo di POST/PUT delle misure prima di qualsiasi accesso ai dati.</summary>
public class PortionMeasureRequestValidator : IValidator<PortionMeasureRequest>
{
    private const int GramsDecimals = 2;

    public ValidationResult Validate(PortionMeasureRequest input)
    {
        var errors = new Dictionary<string, string[]>();

        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > PortionMeasureConfiguration.NameMaxLength)
        {
            errors["name"] = [$"name must be 1-{PortionMeasureConfiguration.NameMaxLength} characters."];
        }

        if (input.Grams <= 0 || Math.Round(input.Grams, GramsDecimals) <= 0 || input.Grams > MeasureLimits.MaxGrams)
        {
            errors["grams"] = [$"grams must be greater than 0 and at most {MeasureLimits.MaxGrams:0}."];
        }

        if (input.DisplayOrder < 0)
        {
            errors["displayOrder"] = ["displayOrder must be 0 or greater."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
