import type { IconName } from '@/components/shared/iconPaths'

export interface NavigationItem {
  label: string
  /** Percorso della route; per i gruppi è solo una chiave. */
  key: string
  icon?: IconName
  adminOnly?: boolean
  children?: NavigationItem[]
}

export const ISSUES_PATH = '/food-issues'

export const NAVIGATION: NavigationItem[] = [
  { label: 'Dashboard', key: '/dashboard', icon: 'dashboard' },
  { label: 'Diario', key: '/diary', icon: 'diary' },
  { label: 'Analisi diario', key: '/diary/analysis', icon: 'analysis' },
  { label: 'Alimenti', key: '/foods', icon: 'food' },
  { label: 'Ricette', key: '/recipes', icon: 'recipe' },
  { label: 'Confronto ricette', key: '/recipes/compare', icon: 'compare' },
  { label: 'Simulazioni', key: '/daily-simulations', icon: 'simulation' },
  {
    label: 'Configurazione',
    key: 'configurazione',
    icon: 'settings',
    children: [
      { label: 'Nutrienti', key: '/nutrients' },
      { label: 'Sezioni simulazione', key: '/section-configs' },
      { label: 'Marche', key: '/brands' },
      { label: 'Unità di misura', key: '/units' },
      { label: 'Supermercati', key: '/supermarkets' },
      { label: 'Categorie', key: '/categories' }
    ]
  },
  { label: 'Problemi', key: ISSUES_PATH, icon: 'issues', adminOnly: true },
  { label: 'Utenti', key: '/admin/users', icon: 'users', adminOnly: true }
]

const PATHS = NAVIGATION.flatMap((item) => (item.children ?? [item]).map((i) => i.key))

/** Voce attiva: il percorso più specifico che contiene quello corrente; null se nessuno (es. profilo). */
export const activeNavigationKey = (path: string): string | null =>
  PATHS.filter((key) => path === key || path.startsWith(`${key}/`)).sort(
    (a, b) => b.length - a.length
  )[0] ?? null
