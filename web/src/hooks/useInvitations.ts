import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { WorkspaceRole } from '@/models/workspace'
import { invitationService } from '@/services/invitationService'
import { meQueryKey } from './useMe'

export function useInvitations(workspaceId: number, enabled: boolean) {
  return useQuery({
    queryKey: ['workspaces', workspaceId, 'invitations'],
    queryFn: () => invitationService.list(workspaceId),
    enabled,
  })
}

/** Convites e membros: recarrega os dados do espaço e o /me (contagem de membros, espaços do usuário). */
export function useSharingActions(workspaceId: number) {
  const queryClient = useQueryClient()
  const onSuccess = async () => {
    await queryClient.invalidateQueries({ queryKey: ['workspaces', workspaceId] })
    await queryClient.invalidateQueries({ queryKey: meQueryKey })
  }

  return {
    invite: useMutation({
      mutationFn: ({ email, role }: { email: string; role: WorkspaceRole }) => invitationService.create(workspaceId, email, role),
      onSuccess,
    }),
    resend: useMutation({ mutationFn: (id: number) => invitationService.resend(workspaceId, id), onSuccess }),
    revoke: useMutation({ mutationFn: (id: number) => invitationService.revoke(workspaceId, id), onSuccess }),
    changeRole: useMutation({
      mutationFn: ({ userId, role }: { userId: string; role: WorkspaceRole }) => invitationService.changeRole(workspaceId, userId, role),
      onSuccess,
    }),
    removeMember: useMutation({ mutationFn: (userId: string) => invitationService.removeMember(workspaceId, userId), onSuccess }),
  }
}

export type SharingActions = ReturnType<typeof useSharingActions>
