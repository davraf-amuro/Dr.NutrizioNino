namespace Dr.NutrizioNino.Api.Models;

public class Recipe : ISyncTracked
{
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }

    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    /// <summary>Peso effettivo: <see cref="CookedWeightGrams"/> se presente, altrimenti la somma degli ingredienti. Dopo un riscalamento è il peso della porzione, fino al ricalcolo.</summary>
    public decimal WeightGrams { get; set; }

    /// <summary>Peso finale dopo la cottura; null = non indicato. Il ricalcolo dei nutrienti lo conserva.</summary>
    public decimal? CookedWeightGrams { get; set; }

    public Guid UnitOfMeasureId { get; set; }
    public bool IsNutritionStale { get; set; }
    public DateTime? NutrientsCalculatedAt { get; set; }

    public Guid? OwnerId { get; set; }

    public virtual ApplicationUser? Owner { get; set; }
    public virtual UnitOfMeasure UnitOfMeasure { get; set; } = null!;
    public virtual ICollection<RecipeNutrient> RecipeNutrients { get; set; } = [];
    public virtual ICollection<RecipeIngredient> RecipeIngredients { get; set; } = [];

    /// <summary>Misure casalinghe della ricetta ("fetta = 120 g").</summary>
    public virtual ICollection<PortionMeasure> Measures { get; set; } = [];
}
