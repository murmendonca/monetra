import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { workspaceService } from '@/services/workspaceService'
import { meQueryKey } from './useMe'

export const workspacesQueryKey = ['workspaces'] as const

export function useWorkspaceMembers(workspaceId: number | undefined) {
  return useQuery({
    queryKey: [...workspacesQueryKey, workspaceId, 'members'],
    queryFn: () => workspaceService.members(workspaceId!),
    enabled: workspaceId !== undefined,
  })
}

export function useCreateWorkspace() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: workspaceService.create,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: meQueryKey }),
  })
}

export function useRenameWorkspace() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, name }: { id: number; name: string }) => workspaceService.rename(id, name),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: meQueryKey }),
  })
}

export function useDeleteWorkspace() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: workspaceService.remove,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: meQueryKey }),
  })
}

/** Apaga todos os meses do espaço (e, se pedido, os fixos e parcelamentos). Recarrega tudo do espaço. */
export function useClearWorkspaceMonths() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, includeTemplates }: { id: number; includeTemplates: boolean }) => workspaceService.clearMonths(id, includeTemplates),
    onSuccess: (_, { id }) => queryClient.invalidateQueries({ queryKey: ['workspaces', id] }),
  })
}
