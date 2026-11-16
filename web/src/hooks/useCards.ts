import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { CardInput } from '@/models/card'
import { cardService } from '@/services/cardService'

export function useCards(workspaceId: number) {
  return useQuery({ queryKey: ['workspaces', workspaceId, 'cards'], queryFn: () => cardService.list(workspaceId) })
}

/** Cartões mexem nas faturas dos meses abertos: recarrega tudo do espaço. */
export function useCardActions(workspaceId: number) {
  const queryClient = useQueryClient()
  const onSuccess = () => queryClient.invalidateQueries({ queryKey: ['workspaces', workspaceId] })

  return {
    create: useMutation({ mutationFn: (input: CardInput) => cardService.create(workspaceId, input), onSuccess }),
    update: useMutation({
      mutationFn: ({ id, input }: { id: number; input: CardInput }) => cardService.update(workspaceId, id, input),
      onSuccess,
    }),
    setActive: useMutation({
      mutationFn: ({ id, active }: { id: number; active: boolean }) => cardService.setActive(workspaceId, id, active),
      onSuccess,
    }),
  }
}
