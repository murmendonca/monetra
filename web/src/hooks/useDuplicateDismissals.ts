import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { duplicateService } from '@/services/duplicateService'

const key = (workspaceId: number) => ['workspaces', workspaceId, 'duplicate-dismissals'] as const

/** Pares marcados como "não é repetido" no espaço: a lista do mês não mostra "repetido?" para eles. */
export function useDuplicateDismissals(workspaceId: number) {
  return useQuery({ queryKey: key(workspaceId), queryFn: () => duplicateService.list(workspaceId), staleTime: 5 * 60_000 })
}

export function useDuplicateDismissalActions(workspaceId: number) {
  const queryClient = useQueryClient()
  const onSuccess = () => queryClient.invalidateQueries({ queryKey: key(workspaceId) })
  return {
    dismiss: useMutation({ mutationFn: (pair: string) => duplicateService.dismiss(workspaceId, pair), onSuccess }),
    undo: useMutation({ mutationFn: (id: number) => duplicateService.undo(workspaceId, id), onSuccess }),
  }
}
