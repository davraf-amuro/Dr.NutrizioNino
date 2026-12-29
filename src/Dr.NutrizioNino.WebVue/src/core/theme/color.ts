const HEX_RADIX = 16

const channels = (hex: string): number[] => {
  const full = hex.length === 4 ? `#${[...hex.slice(1)].map((c) => c + c).join('')}` : hex
  return [1, 3, 5].map((i) => parseInt(full.slice(i, i + 2), HEX_RADIX))
}

/** Miscela due colori esadecimali: ratio 0 = solo a, 1 = solo b. */
export const mixColors = (a: string, b: string, ratio: number): string => {
  const [from, to] = [channels(a), channels(b)]
  const mixed = from.map((v, i) => Math.round(v + (to[i] - v) * ratio))
  return `#${mixed.map((v) => v.toString(HEX_RADIX).padStart(2, '0')).join('')}`
}
