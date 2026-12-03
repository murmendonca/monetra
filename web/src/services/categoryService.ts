import type { Category } from '@/models/month'
import { api } from './api'

const base = (workspaceId: number) => `/workspaces/${workspaceId}/categories`

export const categoryService = {
  list: (workspaceId: number) => api.get<Category[]>(base(workspaceId)),
  create: (workspaceId: number, name: string) => api.post<Category>(base(workspaceId), { name }),
  update: (workspaceId: number, id: number, input: { name: string; active: boolean }) => api.put<Category>(`${base(workspaceId)}/${id}`, input),
}
