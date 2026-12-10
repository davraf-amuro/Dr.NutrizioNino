using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida la richiesta di estrazione dei nutrienti da immagine prima di chiamare il provider LLM.</summary>
public class ExtractNutrientsRequestValidator : IValidator<ExtractNutrientsRequest>
{
    // Circa 10 MB di immagine: il base64 occupa 4 caratteri ogni 3 byte.
    public const int MaxBase64ImageLength = 14_000_000;

    public ValidationResult Validate(ExtractNutrientsRequest input)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(input.Base64Image))
        {
            errors["base64Image"] = ["base64Image is required."];
        }
        else if (input.Base64Image.Length > MaxBase64ImageLength)
        {
            errors["base64Image"] = [$"base64Image must be at most {MaxBase64ImageLength} characters (about 10 MB of image)."];
        }

        if (string.IsNullOrWhiteSpace(input.ProviderKey))
        {
            errors["providerKey"] = ["providerKey is required."];
        }

        // MediaType: nessuna regola (decisione dell'utente, piano vision-ui-residui).

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
