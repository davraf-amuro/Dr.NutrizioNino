import { ref } from 'vue'
import { useAsyncState } from '@/core/composables/useAsyncState'
import type { FoodIssueDto, FoodIssueFilter } from '@/Interfaces/foodIssues/FoodIssueDto'
import { getFoodIssues, resolveIssue } from '@/modules/foodIssues/api/foodIssues.api'
import { useOpenIssueCounts } from '@/modules/foodIssues/composables/useOpenIssueCounts'

export const useFoodIssues = () => {
  const { isLoading, errorMessage, run } = useAsyncState()
  const { loadOpenCounts } = useOpenIssueCounts()
  const issues = ref<FoodIssueDto[]>([])

  const loadIssues = async (filter: FoodIssueFilter) => {
    const result = await run(() => getFoodIssues(filter))
    if (result) issues.value = result
  }

  // true se la risoluzione è andata a buon fine
  const resolve = async (issue: FoodIssueDto, filter: FoodIssueFilter): Promise<boolean> => {
    const done = await run(async () => {
      await resolveIssue(issue.id)
      return true
    })
    if (!done) return false
    await Promise.all([loadIssues(filter), loadOpenCounts()])
    return true
  }

  return { issues, isLoading, errorMessage, loadIssues, resolve }
}
