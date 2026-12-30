namespace Dr.NutrizioNino.Api.Helpers;

/// <summary>
/// Fonte unica delle formule della scheda energetica: Mifflin-St Jeor sul peso attuale × attività − deficit
/// (piano .ai/plans/2026-12-30-scheda-energetica-progressi, N1–N7). Calcolo puro, senza stato.
/// </summary>
public static class EnergyFormula
{
    /// <summary>Versione salvata sulle schede nuove.</summary>
    public const int CurrentFormulaVersion = 1;

    /// <summary>Età minima e massima accettate: sotto i 18 anni la formula per adulti non vale.</summary>
    public const int MinAgeYears = 18;
    public const int MaxAgeYears = 100;

    /// <summary>BMI sotto cui un peso ideale è sottopeso (OMS): nessun deficit verso quel peso.</summary>
    public const decimal UnderweightBmi = 18.5m;

    /// <summary>Calorie sotto cui la scheda mostra un avviso non bloccante.</summary>
    public const decimal KcalMinWarning = SciaudoneFormula.KcalMinWarning;

    private const string Male = "M";

    // Mifflin-St Jeor: 10 × kg + 6,25 × cm − 5 × età, +5 uomo / −161 donna
    private const decimal BmrPerKg = 10m;
    private const decimal BmrPerCm = 6.25m;
    private const decimal BmrPerYear = 5m;
    private const decimal BmrMaleOffset = 5m;
    private const decimal BmrFemaleOffset = -161m;

    private const decimal ProteinGramsPerIdealKg = 2m;
    private const decimal FatGramsPerIdealKg = 0.8m;
    private const decimal FiberGramsPerThousandKcal = 15m;
    private const decimal ThousandKcal = 1000m;
    private const decimal FiberMinGrams = 25m;

    // Reg. UE 1169/2011, all. XIV
    private const decimal KcalPerCarbGram = 4m;
    private const decimal KcalPerProteinGram = 4m;
    private const decimal KcalPerFiberGram = 2m;
    private const decimal KcalPerFatGram = 9m;

    private const decimal CentimetersPerMeter = 100m;
    private const decimal Percent = 100m;
    private const int Decimals = 1;

    /// <summary>Moltiplicatore del livello di attività (allenamenti inclusi), null se il codice non è noto.</summary>
    public static decimal? ActivityFactor(string? activityCode) => activityCode switch
    {
        "sedentario" => 1.2m,
        "moderato" => 1.375m,
        "attivo" => 1.55m,
        "molto_attivo" => 1.725m,
        _ => null
    };

    /// <summary>Anni compiuti nel giorno indicato.</summary>
    public static int AgeYears(DateOnly birthDate, DateOnly day)
    {
        var age = day.Year - birthDate.Year;
        return birthDate.AddYears(age) > day ? age - 1 : age;
    }

    /// <summary>Metabolismo basale in kcal, non arrotondato.</summary>
    public static decimal Bmr(decimal weightKg, decimal heightCm, int ageYears, string sex) =>
        BmrPerKg * weightKg + BmrPerCm * heightCm - BmrPerYear * ageYears + (sex == Male ? BmrMaleOffset : BmrFemaleOffset);

    /// <summary>Vero se il peso, a quell'altezza, è sottopeso.</summary>
    public static bool IsUnderweight(decimal weightKg, decimal heightCm)
    {
        var meters = heightCm / CentimetersPerMeter;
        return weightKg / (meters * meters) < UnderweightBmi;
    }

    /// <summary>
    /// Scheda completa. Il deficit diventa 0 a peso ideale raggiunto e quando il peso ideale è sottopeso.
    /// I carboidrati prendono le kcal residue: (kcal − 4P − 9G − 2Fibre) / 4, mai sotto zero.
    /// </summary>
    public static EnergyResult Compute(
        decimal weightKg, decimal idealWeightKg, decimal heightCm, int ageYears, string sex, decimal activityFactor, int deficitPct)
    {
        var deficit = weightKg <= idealWeightKg || IsUnderweight(idealWeightKg, heightCm) ? 0 : deficitPct;
        var bmr = Bmr(weightKg, heightCm, ageYears, sex);
        var tdee = bmr * activityFactor;
        var kcal = Math.Round(tdee * (1 - deficit / Percent), Decimals);

        var protein = Math.Round(idealWeightKg * ProteinGramsPerIdealKg, Decimals);
        var fat = Math.Round(idealWeightKg * FatGramsPerIdealKg, Decimals);
        var fiber = Math.Max(FiberMinGrams, Math.Round(kcal / ThousandKcal * FiberGramsPerThousandKcal, Decimals));
        var carbs = (kcal - protein * KcalPerProteinGram - fat * KcalPerFatGram - fiber * KcalPerFiberGram) / KcalPerCarbGram;

        return new EnergyResult(
            activityFactor, deficit, Math.Round(bmr, Decimals), Math.Round(tdee, Decimals), kcal,
            Math.Max(0m, Math.Round(carbs, Decimals)), protein, fiber, fat);
    }
}
