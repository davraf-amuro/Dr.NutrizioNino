import type { ActivityCode } from '@/Interfaces/userProfile/EnergyCardDto'

export interface ActivityLevel {
  value: ActivityCode
  label: string
  description: string
  example?: string
}

/** Livelli e descrizioni mostrati all'utente; i moltiplicatori stanno in EnergyFormula (backend). */
export const ACTIVITY_LEVELS: readonly ActivityLevel[] = [
  {
    value: 'sedentario',
    label: 'Sedentario',
    description: 'Quasi sempre seduto, nessun allenamento regolare.',
    example: 'Es. ufficio e auto.'
  },
  {
    value: 'moderato',
    label: 'Moderato',
    description: 'Seduto, con 1–3 allenamenti leggeri a settimana o camminate quasi quotidiane.'
  },
  {
    value: 'attivo',
    label: 'Attivo',
    description: '3–5 allenamenti a settimana, oppure lavoro in piedi e in movimento.',
    example: 'Es. cameriere.'
  },
  {
    value: 'molto_attivo',
    label: 'Molto attivo',
    description: 'Allenamento intenso 6–7 giorni, oppure lavoro fisico pesante più allenamenti.',
    example: 'Es. muratore che va in palestra.'
  }
]

export const activityLabel = (code: string | null): string | null =>
  ACTIVITY_LEVELS.find((l) => l.value === code)?.label ?? null
