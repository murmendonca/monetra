import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { templateService } from '@/services/templateService'

type Svc = typeof templateService

export function useRecurrences(workspaceId: number) {
  return useQuery({ queryKey: ['workspaces', workspaceId, 'recurrences'], queryFn: () => templateService.recurrences(workspaceId) })
}

export function useInstallmentPlans(workspaceId: number) {
  return useQuery({ queryKey: ['workspaces', workspaceId, 'installment-plans'], queryFn: () => templateService.plans(workspaceId) })
}

/** Mutations de recorrências e parcelamentos. Elas mexem nos meses abertos, então recarregam tudo do espaço. */
export function useTemplateActions(workspaceId: number) {
  const queryClient = useQueryClient()
  const onSuccess = () => queryClient.invalidateQueries({ queryKey: ['workspaces', workspaceId] })

  return {
    createRecurrence: useMutation({ mutationFn: (d: Parameters<Svc['createRecurrence']>[1]) => templateService.createRecurrence(workspaceId, d), onSuccess }),
    updateRecurrence: useMutation({
      mutationFn: ({ id, data }: { id: number; data: Parameters<Svc['updateRecurrence']>[2] }) => templateService.updateRecurrence(workspaceId, id, data),
      onSuccess,
    }),
    endRecurrence: useMutation({
      mutationFn: ({ id, year, month }: { id: number; year: number; month: number }) => templateService.endRecurrence(workspaceId, id, year, month),
      onSuccess,
    }),
    createPlan: useMutation({ mutationFn: (d: Parameters<Svc['createPlan']>[1]) => templateService.createPlan(workspaceId, d), onSuccess }),
    updatePlan: useMutation({
      mutationFn: ({ id, data }: { id: number; data: Parameters<Svc['updatePlan']>[2] }) => templateService.updatePlan(workspaceId, id, data),
      onSuccess,
    }),
    endPlan: useMutation({
      mutationFn: ({ id, year, month }: { id: number; year: number; month: number }) => templateService.endPlan(workspaceId, id, year, month),
      onSuccess,
    }),
  }
}

export type TemplateActions = ReturnType<typeof useTemplateActions>
