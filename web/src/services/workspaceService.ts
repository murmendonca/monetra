import type { Workspace, WorkspaceMember } from '@/models/workspace'
import { api } from './api'

export const workspaceService = {
  list: () => api.get<Workspace[]>('/workspaces'),
  create: (name: string) => api.post<Workspace>('/workspaces', { name }),
  rename: (id: number, name: string) => api.put<void>(`/workspaces/${id}`, { name }),
  members: (id: number) => api.get<WorkspaceMember[]>(`/workspaces/${id}/members`),
}
