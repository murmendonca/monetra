import type { Entry, EntryInput, Group, MonthDetail, MonthNote, MonthNoteInput, MonthView, PurchaseInput } from '@/models/month'
import { api } from './api'

export const monthService = {
  groups: (workspaceId: number) => api.get<Group[]>(`/workspaces/${workspaceId}/groups`),

  get: (workspaceId: number, year: number, month: number) =>
    api.get<MonthView>(`/workspaces/${workspaceId}/months/${year}/${month}`),

  open: (workspaceId: number, year: number, month: number, copyFromPrevious: boolean) =>
    api.post<MonthDetail>(`/workspaces/${workspaceId}/months`, { year, month, copyFromPrevious }),

  createNote: (workspaceId: number, monthId: number, input: MonthNoteInput) =>
    api.post<MonthNote>(`/workspaces/${workspaceId}/months/${monthId}/notes`, input),

  updateNote: (workspaceId: number, monthId: number, noteId: number, input: MonthNoteInput) =>
    api.put<void>(`/workspaces/${workspaceId}/months/${monthId}/notes/${noteId}`, input),

  deleteNote: (workspaceId: number, monthId: number, noteId: number) =>
    api.delete<void>(`/workspaces/${workspaceId}/months/${monthId}/notes/${noteId}`),

  close: (workspaceId: number, monthId: number) => api.post<void>(`/workspaces/${workspaceId}/months/${monthId}/close`),

  reopen: (workspaceId: number, monthId: number) => api.post<void>(`/workspaces/${workspaceId}/months/${monthId}/reopen`),

  createEntry: (workspaceId: number, monthId: number, input: EntryInput & { paid: boolean }) =>
    api.post<Entry>(`/workspaces/${workspaceId}/months/${monthId}/entries`, input),

  updateEntry: (workspaceId: number, entryId: number, input: EntryInput) =>
    api.put<Entry>(`/workspaces/${workspaceId}/entries/${entryId}`, input),

  setPaid: (workspaceId: number, entryId: number, paid: boolean) =>
    api.put<Entry>(`/workspaces/${workspaceId}/entries/${entryId}/paid`, { paid }),

  deleteEntry: (workspaceId: number, entryId: number) => api.delete<void>(`/workspaces/${workspaceId}/entries/${entryId}`),

  addPurchase: (workspaceId: number, entryId: number, input: PurchaseInput & { installments: number }) =>
    api.post<Entry>(`/workspaces/${workspaceId}/entries/${entryId}/purchases`, input),

  updatePurchase: (workspaceId: number, entryId: number, purchaseId: number, input: PurchaseInput) =>
    api.put<Entry>(`/workspaces/${workspaceId}/entries/${entryId}/purchases/${purchaseId}`, input),

  deletePurchase: (workspaceId: number, entryId: number, purchaseId: number) =>
    api.delete<Entry>(`/workspaces/${workspaceId}/entries/${entryId}/purchases/${purchaseId}`),
}
