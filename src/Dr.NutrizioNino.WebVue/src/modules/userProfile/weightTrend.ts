import type { ProfileEntryDto } from '@/Interfaces/userProfile/ProfileEntryDto'
import type { WeightForecastDto } from '@/Interfaces/userProfile/EnergyCardDto'
import { parseDayKey } from '@/core/utils/dayKey'

const MS_PER_DAY = 86_400_000
export const TREND_DAYS = 7

export interface WeightPoint {
  /** Istante della pesata in millisecondi */
  time: number
  weight: number
  /** Media delle pesate degli ultimi TREND_DAYS giorni, compresa questa */
  trend: number
}

/** Pesate in ordine cronologico con la media mobile: attenua le oscillazioni di acqua e pasti. */
export const buildWeightPoints = (entries: ProfileEntryDto[]): WeightPoint[] => {
  const weighed = entries
    .flatMap((e) =>
      e.weightKg === null ? [] : [{ time: parseUtc(e.recordedAt).getTime(), weight: e.weightKg }]
    )
    .sort((a, b) => a.time - b.time)

  return weighed.map((p, index) => {
    const recent = weighed.slice(0, index + 1).filter((o) => o.time > p.time - TREND_DAYS * MS_PER_DAY)
    return { ...p, trend: recent.reduce((sum, o) => sum + o.weight, 0) / recent.length }
  })
}

/** Le date del server sono UTC ma arrivano senza indicazione del fuso. */
export const parseUtc = (value: string): Date =>
  new Date(/(Z|[+-]\d{2}:\d{2})$/.test(value) ? value : `${value}Z`)

const EARLY_MONTH_LAST_DAY = 10
const MID_MONTH_LAST_DAY = 20

/** Es. «metà marzo 2027»: volutamente senza il giorno esatto. */
const approximateDate = (day: string): string => {
  const date = parseDayKey(day)
  const dayOfMonth = date.getDate()
  const part =
    dayOfMonth <= EARLY_MONTH_LAST_DAY ? 'inizio' : dayOfMonth <= MID_MONTH_LAST_DAY ? 'metà' : 'fine'
  return `${part} ${date.toLocaleDateString('it-IT', { month: 'long', year: 'numeric' })}`
}

export const forecastText = (forecast: WeightForecastDto): string => {
  const earliest = approximateDate(forecast.earliest)
  const latest = approximateDate(forecast.latest)
  return earliest === latest ? `verso ${earliest}` : `tra ${earliest} e ${latest}`
}

export const formatGrams = (value: number): string =>
  value.toLocaleString('it-IT', { maximumFractionDigits: 1 })

export const formatKg = (value: number): string => `${formatGrams(value)} kg`
