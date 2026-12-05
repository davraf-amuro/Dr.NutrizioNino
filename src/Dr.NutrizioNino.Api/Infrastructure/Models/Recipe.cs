namespace Dr.NutrizioNino.Api.Models;

public class Recipe : ISyncTracked
{
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }

    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public decimal WeightGrams { get; set; }
    public Guid UnitOfMeasureId { get; set; }
    public bool IsNutritionStale { get; set; }
    public DateTime? NutrientsCalculatedAt { get; set; }

    public Guid? OwnerId { get; set; }

    public virtual ApplicationUser? Owner { get; set; }
    public virtual UnitOfMeasure UnitOfMeasure { get; set; } = null!;
    public virtual ICollection<RecipeNutrient> RecipeNutrients { get; set; } = [];
    public virtual ICollection<RecipeIngredient> RecipeIngredients { get; set; } = [];
}
