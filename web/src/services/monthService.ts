import type { Entry, EntryInput, EntryKind, FollowingCopy, Group, MonthDetail, MonthNote, MonthNoteInput, MonthView, NewPurchaseInput, PurchaseInput } from '@/models/month'
import { api } from './api'

export const monthService = {
  groups: (workspaceId: number) => api.get<Group[]>(`/workspaces/${workspaceId}/groups`),

  createGroup: (workspaceId: number, input: { name: string; kind: EntryKind }) => api.post<Group>(`/workspaces/${workspaceId}/groups`, input),

  updateGroup: (workspaceId: number, groupId: number, input: { name: string; active: boolean; kind?: EntryKind }) =>
    api.put<Group>(`/workspaces/${workspaceId}/groups/${groupId}`, input),

  /** Exclui o grupo; o que estiver nele (lançamentos, fixos, parcelamentos, cartões) vai para moveToGroupId. */
  deleteGroup: (workspaceId: number, groupId: number, moveToGroupId: number | null) =>
    api.delete<void>(`/workspaces/${workspaceId}/groups/${groupId}${moveToGroupId ? `?moveToGroupId=${moveToGroupId}` : ''}`),
  reorderGroups: (workspaceId: number, groupIds: number[]) => api.put<void>(`/workspaces/${workspaceId}/groups/order`, { groupIds }),

  get: (workspaceId: number, year: number, month: number) => api.get<MonthView>(`/workspaces/${workspaceId}/months/${year}/${month}`),

  open: (workspaceId: number, year: number, month: number, copyFromPrevious: boolean) =>
    api.post<MonthDetail>(`/workspaces/${workspaceId}/months`, { year, month, copyFromPrevious }),

  createNote: (workspaceId: number, monthId: number, input: MonthNoteInput) => api.post<MonthNote>(`/workspaces/${workspaceId}/months/${monthId}/notes`, input),

  updateNote: (workspaceId: number, monthId: number, noteId: number, input: MonthNoteInput) => api.put<void>(`/workspaces/${workspaceId}/months/${monthId}/notes/${noteId}`, input),

  deleteNote: (workspaceId: number, monthId: number, noteId: number) => api.delete<void>(`/workspaces/${workspaceId}/months/${monthId}/notes/${noteId}`),

  close: (workspaceId: number, monthId: number) => api.post<void>(`/workspaces/${workspaceId}/months/${monthId}/close`),

  reopen: (workspaceId: number, monthId: number) => api.post<void>(`/workspaces/${workspaceId}/months/${monthId}/reopen`),

  createEntry: (workspaceId: number, monthId: number, input: EntryInput & { paid: boolean }) => api.post<Entry>(`/workspaces/${workspaceId}/months/${monthId}/entries`, input),

  updateEntry: (workspaceId: number, entryId: number, input: EntryInput) => api.put<Entry>(`/workspaces/${workspaceId}/entries/${entryId}`, input),

  listFollowingCopies: (workspaceId: number, entryId: number) => api.get<FollowingCopy[]>(`/workspaces/${workspaceId}/entries/${entryId}/following-copies`),

  setPaid: (workspaceId: number, entryId: number, paid: boolean) => api.put<Entry>(`/workspaces/${workspaceId}/entries/${entryId}/paid`, { paid }),

  /** `includeFollowing`: também os pendentes dos meses seguintes (encerra o fixo/parcelamento ou apaga as cópias do avulso). */
  deleteEntry: (workspaceId: number, entryId: number, includeFollowing = false) =>
    api.delete<void>(`/workspaces/${workspaceId}/entries/${entryId}${includeFollowing ? '?includeFollowing=true' : ''}`),

  addPurchase: (workspaceId: number, entryId: number, input: NewPurchaseInput) => api.post<Entry>(`/workspaces/${workspaceId}/entries/${entryId}/purchases`, input),

  updatePurchase: (workspaceId: number, entryId: number, purchaseId: number, input: PurchaseInput) =>
    api.put<Entry>(`/workspaces/${workspaceId}/entries/${entryId}/purchases/${purchaseId}`, input),

  deletePurchase: (workspaceId: number, entryId: number, purchaseId: number) => api.delete<Entry>(`/workspaces/${workspaceId}/entries/${entryId}/purchases/${purchaseId}`),
}
