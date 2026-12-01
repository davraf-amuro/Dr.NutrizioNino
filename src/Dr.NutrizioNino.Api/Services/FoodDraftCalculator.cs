using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>Calcoli puri della bozza alimento: unità, base per 100, coerenza dei valori, token di conferma.</summary>
public static class FoodDraftCalculator
{
    /// <summary>Nomi dei nutrienti del catalogo usati nei controlli di coerenza.</summary>
    public static class NutrientNames
    {
        public const string Energy = "Energia";
        public const string Fat = "Grassi";
        public const string SaturatedFat = "Grassi Saturi";
        public const string Carbohydrates = "Carboidrati";
        public const string Sugars = "Zuccheri";
        public const string Fibre = "Fibre";
        public const string Protein = "Proteine";
        public const string Salt = "Sale";
        public const string Sodium = "Sodio";
        public const string Polyols = "Polioli";
        public const string Alcohol = "Alcol";
    }

    /// <summary>I 7 nutrienti obbligatori della tabella UE (Reg. 1169/2011): get_food li mostra sempre, anche a 0.</summary>
    public static readonly IReadOnlyList<string> MandatoryNutrientNames =
    [
        NutrientNames.Energy,
        NutrientNames.Fat,
        NutrientNames.SaturatedFat,
        NutrientNames.Carbohydrates,
        NutrientNames.Sugars,
        NutrientNames.Protein,
        NutrientNames.Salt,
    ];

    /// <summary>Quantità di riferimento dell'alimento: i valori si salvano per 100 g/ml.</summary>
    public const decimal ReferenceQuantity = 100m;

    /// <summary>Massimo rappresentabile da Foods_Nutrients.Quantity, numeric(7,3).</summary>
    public const decimal MaxStoredValue = 9999.999m;

    /// <summary>Decimali di Foods_Nutrients.Quantity.</summary>
    public const int StoredDecimals = 3;

    // Coefficienti energetici del Reg. UE 1169/2011 all. XIV (kcal per grammo) e rapporto sale/sodio.
    private const decimal KcalPerGramProtein = 4m;
    private const decimal KcalPerGramCarbohydrate = 4m;
    private const decimal KcalPerGramFat = 9m;
    private const decimal KcalPerGramFibre = 2m;
    private const decimal KcalPerGramPolyols = 2.4m;
    private const decimal KcalPerGramAlcohol = 7m;
    private const decimal SaltPerSodium = 2.5m;
    private const decimal MilligramsPerGram = 1000m;

    // Tolleranze degli avvisi: assolute e relative, vince la più larga.
    private const decimal EnergyToleranceKcal = 20m;
    private const decimal EnergyToleranceRatio = 0.15m;
    private const decimal SaltToleranceGrams = 0.05m;
    private const decimal SaltToleranceRatio = 0.2m;
    private const decimal MacroSumTolerance = 1m;

    private static readonly Dictionary<string, string> _unitSynonyms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["g"] = "gr",
        ["gr"] = "gr",
        ["grammi"] = "gr",
        ["mg"] = "mg",
        ["mcg"] = "mcg",
        ["µg"] = "mcg",
        ["μg"] = "mcg",
        ["ug"] = "mcg",
        ["kcal"] = "kcal",
        ["kj"] = "kJ",
        ["ml"] = "ml",
    };

    /// <summary>Porta l'unità scritta sull'etichetta all'abbreviazione usata nel catalogo (es. g → gr, µg → mcg).</summary>
    public static string NormalizeUnit(string unit)
    {
        var trimmed = unit.Trim();
        return _unitSynonyms.TryGetValue(trimmed, out var canonical) ? canonical : trimmed;
    }

    /// <summary>Riporta un valore dell'etichetta alla base per 100 g/ml.</summary>
    public static decimal ToPer100(decimal value, string basis, decimal? servingSize) =>
        basis == NutrientBasis.PerServing
            ? value * ReferenceQuantity / servingSize!.Value
            : value;

    /// <summary>Arrotonda alla precisione della colonna di salvataggio.</summary>
    public static decimal RoundForStorage(decimal value) =>
        Math.Round(value, StoredDecimals, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Controlli di plausibilità sui valori per 100 (in unità di catalogo). Restituisce avvisi, non errori,
    /// ciascuno con il codice stabile di <see cref="FoodIssueCodes"/> e il testo per l'utente.
    /// </summary>
    public static IList<FoodWarning> CheckCoherence(IReadOnlyDictionary<string, decimal> per100ByName, string referenceUnit)
    {
        var warnings = new List<FoodWarning>();
        decimal? Get(string name) => per100ByName.TryGetValue(name, out var v) ? v : null;

        var fat = Get(NutrientNames.Fat);
        var saturated = Get(NutrientNames.SaturatedFat);
        var carbs = Get(NutrientNames.Carbohydrates);
        var sugars = Get(NutrientNames.Sugars);
        var fibre = Get(NutrientNames.Fibre);
        var protein = Get(NutrientNames.Protein);
        var salt = Get(NutrientNames.Salt);
        var sodium = Get(NutrientNames.Sodium);
        var energy = Get(NutrientNames.Energy);
        var polyols = Get(NutrientNames.Polyols);
        var alcohol = Get(NutrientNames.Alcohol);

        if (saturated > fat)
        {
            warnings.Add(new FoodWarning(
                FoodIssueCodes.SaturatedGreaterThanFat,
                null,
                $"Grassi saturi ({saturated:0.###} g) maggiori dei grassi totali ({fat:0.###} g)."));
        }

        if (sugars > carbs)
        {
            warnings.Add(new FoodWarning(
                FoodIssueCodes.SugarsGreaterThanCarbohydrates,
                null,
                $"Zuccheri ({sugars:0.###} g) maggiori dei carboidrati totali ({carbs:0.###} g)."));
        }

        if (referenceUnit == FoodReferenceUnit.Grams)
        {
            var macroSum = (fat ?? 0) + (carbs ?? 0) + (protein ?? 0) + (fibre ?? 0) + (salt ?? 0) + (alcohol ?? 0);
            if (macroSum > ReferenceQuantity + MacroSumTolerance)
            {
                warnings.Add(new FoodWarning(
                    FoodIssueCodes.MacroSumOver100,
                    null,
                    $"La somma di grassi, carboidrati, proteine, fibre, sale e alcol è {macroSum:0.##} g su 100 g: probabile valore per porzione o letto male."));
            }
        }

        if (energy is { } kcal && (fat.HasValue || carbs.HasValue || protein.HasValue || alcohol.HasValue))
        {
            // In etichetta UE i carboidrati comprendono i polioli, che però valgono 2,4 kcal/g invece di 4.
            var polyolGrams = Math.Min(polyols ?? 0, carbs ?? polyols ?? 0);
            var expected = (protein ?? 0) * KcalPerGramProtein
                + ((carbs ?? 0) - polyolGrams) * KcalPerGramCarbohydrate
                + polyolGrams * KcalPerGramPolyols
                + (fat ?? 0) * KcalPerGramFat
                + (fibre ?? 0) * KcalPerGramFibre
                + (alcohol ?? 0) * KcalPerGramAlcohol;
            var tolerance = Math.Max(EnergyToleranceKcal, kcal * EnergyToleranceRatio);
            if (Math.Abs(kcal - expected) > tolerance)
            {
                warnings.Add(new FoodWarning(
                    FoodIssueCodes.EnergyMismatch,
                    null,
                    $"Energia dichiarata {kcal:0.#} kcal, calcolata dai macro {expected:0.#} kcal: verifica kcal/kJ e i macro."));
            }
        }

        if (salt is { } saltGrams && sodium is { } sodiumMg)
        {
            var expectedSalt = sodiumMg * SaltPerSodium / MilligramsPerGram;
            var tolerance = Math.Max(SaltToleranceGrams, saltGrams * SaltToleranceRatio);
            if (Math.Abs(saltGrams - expectedSalt) > tolerance)
            {
                warnings.Add(new FoodWarning(
                    FoodIssueCodes.SaltSodiumMismatch,
                    null,
                    $"Sale {saltGrams:0.###} g non coerente col sodio {sodiumMg:0.#} mg (atteso {expectedSalt:0.###} g = sodio × 2,5)."));
            }
        }

        return warnings;
    }

    /// <summary>
    /// Token di conferma: HMAC-SHA256 del contenuto che verrà salvato. Cambia se cambia anche un solo valore,
    /// quindi create/update salvano esattamente ciò che l'utente ha visto nella preview.
    /// </summary>
    public static string ComputeToken(FoodInfo food, Guid? foodId, byte[] key)
    {
        var sb = new StringBuilder();
        sb.Append(foodId?.ToString() ?? "new").Append('|')
          .Append(food.Name).Append('|')
          .Append(food.Quantity.ToString("0.###", CultureInfo.InvariantCulture)).Append('|')
          .Append(food.UnitOfMeasureId).Append('|')
          .Append(food.BrandId?.ToString() ?? "-").Append('|')
          .Append(food.Barcode ?? "-").Append('|')
          .AppendJoin(',', (food.CategoryIds ?? []).Order()).Append('|')
          .AppendJoin(',', (food.SupermarketIds ?? []).Order()).Append('|');

        foreach (var n in food.Nutrients.OrderBy(n => n.NutrientId))
        {
            sb.Append(n.NutrientId).Append(':')
              .Append(n.Quantity.ToString("0.###", CultureInfo.InvariantCulture)).Append(':')
              .Append(n.UnitOfMeasureId).Append(';');
        }

        var mac = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexString(mac.AsSpan(0, 16)).ToLowerInvariant();
    }

    /// <summary>Confronto a tempo costante di due token.</summary>
    public static bool TokensMatch(string expected, string? provided) =>
        provided is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(provided.Trim().ToLowerInvariant()));
}
