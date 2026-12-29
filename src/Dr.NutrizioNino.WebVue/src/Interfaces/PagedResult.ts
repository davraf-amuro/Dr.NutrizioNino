/** Una pagina di risultati dal backend: righe, totale delle righe filtrate, pagina (da 1) e dimensione. */
export interface PagedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
}

/** Righe per pagina delle griglie paginate dal backend (alimenti, ricette). */
export const DASHBOARD_PAGE_SIZE = 15
