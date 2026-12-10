namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Nutriente fotografato alla registrazione di una voce di diario: il passato non cambia se l'alimento o la ricetta
/// vengono modificati. <see cref="Quantity"/> è già riferita ai grammi della voce.
/// </summary>
public class DiaryEntryNutrient
{
    public Guid EntryId { get; set; }
    public Guid NutrientId { get; set; }
    public decimal Quantity { get; set; }

    public virtual FoodDiaryEntry Entry { get; set; } = null!;
    public virtual Nutrient Nutrient { get; set; } = null!;
}
