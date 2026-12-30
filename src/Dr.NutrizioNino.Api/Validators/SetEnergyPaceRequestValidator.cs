using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto.Auth;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Ritmo: solo i valori di <see cref="EnergyPace"/>.</summary>
public class SetEnergyPaceRequestValidator : IValidator<SetEnergyPaceRequest>
{
    public ValidationResult Validate(SetEnergyPaceRequest input) =>
        EnergyPace.DeficitPct(input.Pace) is not null
            ? ValidationResult.Success()
            : ValidationResult.Failure(new Dictionary<string, string[]>
            {
                ["pace"] = [$"Valori ammessi: {EnergyPace.Slow}, {EnergyPace.Standard}, {EnergyPace.Fast}."]
            });
}
