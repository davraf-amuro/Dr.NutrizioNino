namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Voce del diario alimentare: cosa l'utente ha mangiato e quando.
/// <see cref="FoodId"/> nullo = voce provvisoria (alimento non ancora nel DB), da riconciliare.
/// </summary>
public class FoodDiaryEntry : ISyncTracked
{
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }

    /// <summary>Generato dal client (telefono) per rendere idempotenti i tentativi ripetuti.</summary>
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Momento del pasto con l'offset del dispositivo: il giorno del diario è quello locale.</summary>
    public DateTimeOffset EatenAt { get; set; }
    public Guid? SectionId { get; set; }
    public Guid? FoodId { get; set; }

    /// <summary>Nome dell'alimento al momento della registrazione, oppure testo libero se provvisoria.</summary>
    public string FoodName { get; set; } = null!;
    public decimal Grams { get; set; }
    public string Source { get; set; } = null!;
    public DateTime CreatedAt { get; set; }

    public virtual DailySimulationSection? Section { get; set; }
    public virtual Food? Food { get; set; }
}

/// <summary>Valori ammessi per <see cref="FoodDiaryEntry.Source"/> (CHECK CK_FoodDiaryEntries_Source).</summary>
public static class FoodDiarySource
{
    public const string Photodrop = "photodrop";
    public const string Web = "web";
    public const string Android = "android";
}
