import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { EntryInput, EntryKind, MonthNoteInput, NewPurchaseInput } from '@/models/month'
import { monthService } from '@/services/monthService'

export const monthQueryKey = (workspaceId: number, year: number, month: number) => ['workspaces', workspaceId, 'months', year, month] as const

export function useGroups(workspaceId: number) {
  return useQuery({
    queryKey: ['workspaces', workspaceId, 'groups'],
    queryFn: () => monthService.groups(workspaceId),
    staleTime: 5 * 60_000,
  })
}

export function useMonth(workspaceId: number, year: number, month: number) {
  return useQuery({
    queryKey: monthQueryKey(workspaceId, year, month),
    queryFn: () => monthService.get(workspaceId, year, month),
  })
}

/** Cadastro de grupos. Mudam a tela de todos os meses, então recarregam tudo do espaço. */
export function useGroupActions(workspaceId: number) {
  const queryClient = useQueryClient()
  const onSuccess = () => queryClient.invalidateQueries({ queryKey: ['workspaces', workspaceId] })
  return {
    create: useMutation({ mutationFn: (input: { name: string; kind: EntryKind }) => monthService.createGroup(workspaceId, input), onSuccess }),
    update: useMutation({
      mutationFn: ({ groupId, input }: { groupId: number; input: { name: string; active: boolean } }) => monthService.updateGroup(workspaceId, groupId, input),
      onSuccess,
    }),
    reorder: useMutation({ mutationFn: (groupIds: number[]) => monthService.reorderGroups(workspaceId, groupIds), onSuccess }),
    remove: useMutation({
      mutationFn: ({ groupId, moveToGroupId }: { groupId: number; moveToGroupId: number | null }) => monthService.deleteGroup(workspaceId, groupId, moveToGroupId),
      onSuccess,
    }),
  }
}

/** Todas as ações do mês; cada uma recarrega o mês (lançamentos + resumo) ao terminar. */
export function useMonthActions(workspaceId: number, year: number, month: number) {
  const queryClient = useQueryClient()
  const key = monthQueryKey(workspaceId, year, month)
  const refresh = () => queryClient.invalidateQueries({ queryKey: key })

  return {
    open: useMutation({
      mutationFn: (copyFromPrevious: boolean) => monthService.open(workspaceId, year, month, copyFromPrevious),
      onSuccess: refresh,
    }),
    saveNote: useMutation({
      mutationFn: async ({ monthId, noteId, input }: { monthId: number; noteId?: number; input: MonthNoteInput }) => {
        if (noteId === undefined) await monthService.createNote(workspaceId, monthId, input)
        else await monthService.updateNote(workspaceId, monthId, noteId, input)
      },
      onSuccess: refresh,
    }),
    deleteNote: useMutation({
      mutationFn: ({ monthId, noteId }: { monthId: number; noteId: number }) => monthService.deleteNote(workspaceId, monthId, noteId),
      onSuccess: refresh,
    }),
    setClosed: useMutation({
      mutationFn: ({ monthId, closed }: { monthId: number; closed: boolean }) => (closed ? monthService.close(workspaceId, monthId) : monthService.reopen(workspaceId, monthId)),
      onSuccess: refresh,
    }),
    createEntry: useMutation({
      mutationFn: ({ monthId, input }: { monthId: number; input: EntryInput & { paid: boolean } }) => monthService.createEntry(workspaceId, monthId, input),
      onSuccess: refresh,
    }),
    updateEntry: useMutation({
      mutationFn: ({ entryId, input }: { entryId: number; input: EntryInput }) => monthService.updateEntry(workspaceId, entryId, input),
      // Virar parcelamento também lança parcelas nos meses seguintes e cria o parcelamento: recarrega tudo do espaço.
      onSuccess: (_, { input }) =>
        input.totalInstallments || input.applyAmountToFollowing || input.makeRecurring ? queryClient.invalidateQueries({ queryKey: ['workspaces', workspaceId] }) : refresh(),
    }),
    setPaid: useMutation({
      mutationFn: ({ entryId, paid }: { entryId: number; paid: boolean }) => monthService.setPaid(workspaceId, entryId, paid),
      onSuccess: refresh,
    }),
    deleteEntry: useMutation({
      mutationFn: (entryId: number) => monthService.deleteEntry(workspaceId, entryId),
      onSuccess: refresh,
    }),
    // Compras parceladas mexem em outros meses e no progresso dos parcelamentos: recarrega tudo do espaço.
    addPurchase: useMutation({
      mutationFn: ({ entryId, input }: { entryId: number; input: NewPurchaseInput }) => monthService.addPurchase(workspaceId, entryId, input),
      onSuccess: () => queryClient.invalidateQueries({ queryKey: ['workspaces', workspaceId] }),
    }),
    deletePurchase: useMutation({
      mutationFn: ({ entryId, purchaseId }: { entryId: number; purchaseId: number }) => monthService.deletePurchase(workspaceId, entryId, purchaseId),
      onSuccess: () => queryClient.invalidateQueries({ queryKey: ['workspaces', workspaceId] }),
    }),
  }
}

export type MonthActions = ReturnType<typeof useMonthActions>

/** Cópias avulsas do lançamento nos meses seguintes: para perguntar se o novo valor vale para elas também. */
export const followingCopiesQuery = (workspaceId: number, entryId: number) => ({
  queryKey: ['workspaces', workspaceId, 'entries', entryId, 'following-copies'],
  queryFn: () => monthService.listFollowingCopies(workspaceId, entryId),
})

export function useFollowingCopies(workspaceId: number, entryId: number | null) {
  return useQuery({ ...followingCopiesQuery(workspaceId, entryId ?? 0), enabled: entryId !== null })
}
