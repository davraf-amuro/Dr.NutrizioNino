import { onScopeDispose, ref, type Ref } from 'vue'

/** Sotto questa larghezza: menu a cassetto e tabelle mostrate come card. */
export const MOBILE_QUERY = '(max-width: 767px)'
/** Tablet: la barra laterale parte compressa. */
export const COMPACT_QUERY = '(max-width: 1199px)'

export const useMediaQuery = (query: string): Ref<boolean> => {
  const list = window.matchMedia(query)
  const matches = ref(list.matches)
  const update = (event: MediaQueryListEvent) => {
    matches.value = event.matches
  }
  list.addEventListener('change', update)
  onScopeDispose(() => list.removeEventListener('change', update))
  return matches
}
