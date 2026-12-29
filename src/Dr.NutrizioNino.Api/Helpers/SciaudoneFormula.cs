namespace Dr.NutrizioNino.Api.Helpers;

/// <summary>
/// Fonte unica delle formule della scheda Sciaudone (briefs/20260816-02.md).
/// Dalla versione 3 tutte le voci si calcolano sul peso ideale (decisione utente 2026-12-29,
/// piano .ai/plans/2026-12-29-sciaudone-peso-ideale); il brief usava il peso attuale per kcal e grassi.
/// Calcolo puro e senza stato: nessun accesso a DB, nessuna dipendenza.
/// </summary>
public static class SciaudoneFormula
{
    /// <summary>Calorie giornaliere per ogni kg di peso ideale.</summary>
    public const decimal KcalPerKg = 22m;

    /// <summary>Grammi di proteine per ogni kg di peso ideale.</summary>
    public const decimal ProteinGramsPerIdealKg = 2m;

    /// <summary>Grammi di grassi per ogni kg di peso ideale.</summary>
    public const decimal FatGramsPerKg = 0.66m;

    /// <summary>Blocco calorico di riferimento per il calcolo delle fibre.</summary>
    public const decimal FiberKcalBlock = 1000m;

    /// <summary>Grammi di fibre per ogni blocco calorico di riferimento.</summary>
    public const decimal FiberGramsPerBlock = 15m;

    /// <summary>
    /// Quota calorica fissa sottratta prima di ricavare i carboidrati (75 × 13.2).
    /// Costante per scelta esplicita del committente: non viene riparametrata sul peso
    /// dell'utente, quindi il bilancio kcal = 4P + 9F + 4C chiude solo intorno ai 75 kg.
    /// </summary>
    public const decimal ProteinFatKcalAllowance = 990m;

    /// <summary>Calorie per grammo di carboidrati.</summary>
    public const decimal KcalPerCarbGram = 4m;

    /// <summary>Calorie per grammo di proteine (Reg. UE 1169/2011, all. XIV).</summary>
    public const decimal KcalPerProteinGram = 4m;

    /// <summary>Calorie per grammo di grassi (Reg. UE 1169/2011, all. XIV).</summary>
    public const decimal KcalPerFatGram = 9m;

    /// <summary>Quota minima delle kcal da grassi sotto cui la scheda mostra un avviso (LARN: 20–35% En).</summary>
    public const decimal FatMinKcalShare = 0.20m;

    /// <summary>Grammi minimi di grassi per kg di peso di calcolo sotto cui la scheda mostra un avviso.</summary>
    public const decimal FatMinGramsPerKg = 0.5m;

    /// <summary>Calorie giornaliere sotto cui la scheda mostra un avviso non bloccante.</summary>
    public const decimal KcalMinWarning = 1200m;

    /// <summary>Prima versione calcolata sul peso ideale: le precedenti usano il peso attuale per kcal, grassi e g/kg.</summary>
    public const int IdealWeightFormulaVersion = 3;

    /// <summary>
    /// Versione della formula usata per le schede nuove: 1 = brief originale, 2 = più carboidrati a quota residua,
    /// 3 = tutto sul peso ideale.
    /// </summary>
    public const int CurrentFormulaVersion = IdealWeightFormulaVersion;

    /// <summary>Cifre decimali dei valori persistiti (colonne decimal(6,1)).</summary>
    private const int Decimals = 1;

    /// <summary>Cifre decimali dei rapporti informativi (g/kg, quota kcal).</summary>
    private const int RatioDecimals = 2;

    /// <summary>Calorie giornaliere per il dimagrimento: peso di calcolo (ideale) × 22.</summary>
    public static decimal Kcal(decimal weightKg) =>
        Math.Round(weightKg * KcalPerKg, Decimals);

    /// <summary>Proteine giornaliere in grammi: peso ideale × 2.</summary>
    public static decimal ProteinGrams(decimal idealWeightKg) =>
        Math.Round(idealWeightKg * ProteinGramsPerIdealKg, Decimals);

    /// <summary>Grassi giornalieri in grammi: peso di calcolo (ideale) × 0.66.</summary>
    public static decimal FatGrams(decimal weightKg) =>
        Math.Round(weightKg * FatGramsPerKg, Decimals);

    /// <summary>Fibre giornaliere in grammi: (calorie / 1000) × 15.</summary>
    public static decimal FiberGrams(decimal kcal) =>
        Math.Round(kcal / FiberKcalBlock * FiberGramsPerBlock, Decimals);

    /// <summary>Carboidrati giornalieri in grammi: (calorie − 990) / 4.</summary>
    public static decimal CarbGrams(decimal kcal) =>
        Math.Round((kcal - ProteinFatKcalAllowance) / KcalPerCarbGram, Decimals);

    /// <summary>
    /// Carboidrati a quota residua: (calorie − 4 × proteine − 9 × grassi) / 4, mai sotto zero.
    /// Chiude il bilancio kcal = 4P + 9F + 4C per qualsiasi peso, a differenza di <see cref="CarbGrams"/>.
    /// </summary>
    public static decimal CarbGramsResidual(decimal kcal, decimal proteinG, decimal fatG) =>
        Math.Max(0m, Math.Round((kcal - proteinG * KcalPerProteinGram - fatG * KcalPerFatGram) / KcalPerCarbGram, Decimals));

    /// <summary>Grammi per kg di peso corporeo (informativo), null se il peso non è positivo.</summary>
    public static decimal? GramsPerKg(decimal grams, decimal? weightKg) =>
        weightKg is > 0 ? Math.Round(grams / weightKg.Value, RatioDecimals) : null;

    /// <summary>Quota delle calorie che arriva dai grassi (0–1), null se le calorie non sono positive.</summary>
    public static decimal? FatKcalShare(decimal fatG, decimal kcal) =>
        kcal > 0 ? Math.Round(fatG * KcalPerFatGram / kcal, RatioDecimals) : null;
}
