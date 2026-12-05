using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida il nome del dispositivo di POST device-tokens, prima di qualsiasi accesso ai dati.</summary>
public class CreateDeviceTokenRequestValidator : IValidator<CreateDeviceTokenRequest>
{
    public ValidationResult Validate(CreateDeviceTokenRequest input)
    {
        var errors = new Dictionary<string, string[]>();

        var name = input?.Name?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            errors["name"] = ["name is required."];
        }
        else if (name.Length > SyncLimits.DeviceNameMaxLength)
        {
            errors["name"] = [$"name must be at most {SyncLimits.DeviceNameMaxLength} characters."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
