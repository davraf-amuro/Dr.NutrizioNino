const quantityFormat = new Intl.NumberFormat('it-IT', { maximumFractionDigits: 2 })
const gramsFormat = new Intl.NumberFormat('it-IT', { maximumFractionDigits: 1 })

// Virgola decimale e nessun decimale inutile: 2 → "2", 0.5 → "0,5"
export const formatQuantity = (value: number): string => quantityFormat.format(value)

export const formatGrams = (value: number): string => `${gramsFormat.format(value)} g`

// "2 × cucchiaio (40 g)" con misura, "40 g" senza
export const formatAmount = (
  grams: number,
  measureLabel: string | null,
  measureQuantity: number | null
): string =>
  measureLabel && measureQuantity !== null
    ? `${formatQuantity(measureQuantity)} × ${measureLabel} (${formatGrams(grams)})`
    : formatGrams(grams)
