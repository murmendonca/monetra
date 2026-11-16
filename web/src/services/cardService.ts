import type { Card, CardInput } from '@/models/card'
import { api } from './api'

export const cardService = {
  list: (workspaceId: number) => api.get<Card[]>(`/workspaces/${workspaceId}/cards`),
  create: (workspaceId: number, input: CardInput) => api.post<Card>(`/workspaces/${workspaceId}/cards`, input),
  update: (workspaceId: number, id: number, input: CardInput) => api.put<Card>(`/workspaces/${workspaceId}/cards/${id}`, input),
  setActive: (workspaceId: number, id: number, active: boolean) =>
    api.put<void>(`/workspaces/${workspaceId}/cards/${id}/active`, { active }),
}
