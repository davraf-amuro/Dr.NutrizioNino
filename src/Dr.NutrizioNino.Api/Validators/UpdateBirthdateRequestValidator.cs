using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Models.Dto.Auth;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Data di nascita: non futura ed età entro l'intervallo della scheda energetica.</summary>
public class UpdateBirthdateRequestValidator(TimeProvider timeProvider) : IValidator<UpdateBirthdateRequest>
{
    public ValidationResult Validate(UpdateBirthdateRequest input)
    {
        var age = EnergyFormula.AgeYears(input.DateOfBirth, UserDay.Today(timeProvider));

        return age is >= EnergyFormula.MinAgeYears and <= EnergyFormula.MaxAgeYears
            ? ValidationResult.Success()
            : ValidationResult.Failure(new Dictionary<string, string[]>
            {
                ["dateOfBirth"] = [$"L'età deve essere compresa tra {EnergyFormula.MinAgeYears} e {EnergyFormula.MaxAgeYears} anni."]
            });
    }
}
