namespace Dr.NutrizioNino.Api.Models;

public partial class Food
{
    // IsRecipe e RecipeIngredients rimossi: le ricette sono ora nella tabella separata Recipes

    /// <summary>Misure casalinghe dell'alimento ("cucchiaio = 20 g").</summary>
    public virtual ICollection<PortionMeasure> Measures { get; set; } = [];
}
