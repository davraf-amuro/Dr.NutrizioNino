using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;
using ModelContextProtocol;

namespace Dr.NutrizioNino.Api.Mcp;

/// <summary>Traduce validazione ed errori di dominio in <see cref="McpException"/>, il cui messaggio arriva intatto al modello.</summary>
internal static class McpGuard
{
    /// <summary>Lancia <see cref="McpException"/> con gli errori di campo se l'input non è valido.</summary>
    public static void Validate<T>(IValidator<T> validator, T input)
    {
        var result = validator.Validate(input);
        if (!result.IsValid)
        {
            throw new McpException("Invalid input: " + string.Join(" ", result.Errors.SelectMany(e => e.Value)));
        }
    }

    /// <summary>Esegue l'operazione convertendo le <see cref="FoodDraftException"/> in <see cref="McpException"/>.</summary>
    public static async Task<T> RunAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (FoodDraftException ex)
        {
            throw new McpException(ex.Message, ex);
        }
    }
}
