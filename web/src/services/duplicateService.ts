import { api } from './api'

/** Par de nomes marcado como "não é repetido" (chave: os dois nomes normalizados, em ordem, unidos por "|"). */
export interface DuplicateDismissal {
  id: number
  key: string
}

const base = (workspaceId: number) => `/workspaces/${workspaceId}/duplicate-dismissals`

export const duplicateService = {
  list: (workspaceId: number) => api.get<DuplicateDismissal[]>(base(workspaceId)),
  dismiss: (workspaceId: number, key: string) => api.post<DuplicateDismissal>(base(workspaceId), { key }),
  undo: (workspaceId: number, id: number) => api.delete<void>(`${base(workspaceId)}/${id}`),
}
