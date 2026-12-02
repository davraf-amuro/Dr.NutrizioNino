const pad = (n: number): string => String(n).padStart(2, '0')

// Data locale in formato YYYY-MM-DD (non UTC: il giorno del diario è quello locale)
export const toDayKey = (date: Date): string =>
  `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`

export const parseDayKey = (day: string): Date => {
  const [y, m, d] = day.split('-').map(Number)
  return new Date(y, m - 1, d)
}

export const shiftDayKey = (day: string, delta: number): string => {
  const date = parseDayKey(day)
  date.setDate(date.getDate() + delta)
  return toDayKey(date)
}

export const todayKey = (): string => toDayKey(new Date())

export const timeKey = (date: Date): string => `${pad(date.getHours())}:${pad(date.getMinutes())}`

// ISO 8601 con offset locale (es. 2026-12-01T13:05:00+01:00) da giorno e ora locali
export const toIsoWithOffset = (day: string, time: string): string => {
  const [h, min] = time.split(':').map(Number)
  const date = parseDayKey(day)
  date.setHours(h, min, 0, 0)
  const offsetMin = -date.getTimezoneOffset()
  const sign = offsetMin >= 0 ? '+' : '-'
  const abs = Math.abs(offsetMin)
  return `${day}T${pad(h)}:${pad(min)}:00${sign}${pad(Math.floor(abs / 60))}:${pad(abs % 60)}`
}

export const formatDayLabel = (day: string): string =>
  parseDayKey(day).toLocaleDateString('it-IT', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric'
  })
