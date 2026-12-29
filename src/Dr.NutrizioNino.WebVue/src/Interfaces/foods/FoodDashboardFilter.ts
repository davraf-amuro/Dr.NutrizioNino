/** Filtri della griglia alimenti (GET foods/dashboard): stessa lista in OR, filtri diversi in AND. */
export interface FoodDashboardFilter {
  name: string
  brandIds: string[]
  categoryIds: string[]
  supermarketIds: string[]
}

export const emptyFoodDashboardFilter = (): FoodDashboardFilter => ({
  name: '',
  brandIds: [],
  categoryIds: [],
  supermarketIds: []
})

/** Vero se almeno un criterio è impostato: senza criteri la griglia non si carica. */
export const hasFoodDashboardCriteria = (filter: FoodDashboardFilter): boolean =>
  filter.name.trim().length > 0 ||
  filter.brandIds.length > 0 ||
  filter.categoryIds.length > 0 ||
  filter.supermarketIds.length > 0
