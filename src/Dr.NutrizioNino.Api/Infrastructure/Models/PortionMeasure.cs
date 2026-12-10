namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Misura casalinga di un alimento o di una ricetta ("cucchiaio = 20 g"): i grammi li decide l'utente.
/// Esattamente uno fra <see cref="FoodId"/> e <see cref="RecipeId"/> è valorizzato (CHECK CK_PortionMeasures_Source).
/// </summary>
public class PortionMeasure
{
    public Guid Id { get; set; }
    public Guid? FoodId { get; set; }
    public Guid? RecipeId { get; set; }

    /// <summary>Nome della misura, unico per alimento o ricetta (es. "cucchiaio raso").</summary>
    public string Name { get; set; } = null!;

    public decimal Grams { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime UpdatedAt { get; set; }

    public virtual Food? Food { get; set; }
    public virtual Recipe? Recipe { get; set; }
}
