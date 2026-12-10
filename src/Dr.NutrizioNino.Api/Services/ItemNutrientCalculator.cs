namespace Dr.NutrizioNino.Api.Services;

/// <summary>Valore di un nutriente riferito a una quantità di riferimento (alimento) o al peso della ricetta.</summary>
public readonly record struct NutrientAmount(Guid NutrientId, decimal Quantity);

/// <summary>
/// Calcolo puro dei nutrienti di una voce di diario (alimento o ricetta) per i grammi mangiati, e dei grammi
/// di una misura. Nessun accesso ai dati: è l'unico punto con la formula, così si testa senza database.
/// </summary>
public static class ItemNutrientCalculator
{
    /// <summary>Decimali dello snapshot (colonna DiaryEntryNutrients.Quantity decimal(12,4)).</summary>
    public const int SnapshotDecimals = 4;

    /// <summary>Decimali dei grammi di una voce (colonna FoodDiaryEntries.Grams decimal(7,1)).</summary>
    public const int GramsDecimals = 1;

    /// <summary>
    /// Nutrienti per <paramref name="grams"/>: <c>valore × grammi / riferimento</c>. Il riferimento è la quantità
    /// dell'alimento (di norma 100) o il peso effettivo della ricetta (peso cotto se presente). Riferimento non
    /// positivo = nessun valore calcolabile: lista vuota, come la vista precedente (divisione per NULLIF).
    /// </summary>
    public static IReadOnlyList<NutrientAmount> Calculate(IEnumerable<NutrientAmount> perReference, decimal referenceQuantity, decimal grams)
    {
        if (referenceQuantity <= 0 || grams <= 0)
        {
            return [];
        }

        return perReference
            .Select(n => new NutrientAmount(n.NutrientId, Math.Round(n.Quantity * grams / referenceQuantity, SnapshotDecimals)))
            .ToList();
    }

    /// <summary>Grammi di <paramref name="quantity"/> misure da <paramref name="measureGrams"/> grammi ciascuna.</summary>
    public static decimal GramsFromMeasure(decimal quantity, decimal measureGrams) =>
        Math.Round(quantity * measureGrams, GramsDecimals);
}
