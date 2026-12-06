/** Decimali dei pesi salvati (colonne numeric(6,2)). */
export const WEIGHT_DECIMALS = 2
const WEIGHT_ROUNDING_FACTOR = 10 ** WEIGHT_DECIMALS

/** Somma dei grammi degli ingredienti, arrotondata per evitare artefatti in virgola mobile. */
export const sumIngredientGrams = (items: { quantityGrams: number }[]): number =>
  Math.round(items.reduce((sum, i) => sum + i.quantityGrams, 0) * WEIGHT_ROUNDING_FACTOR) / WEIGHT_ROUNDING_FACTOR
