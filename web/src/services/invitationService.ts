import type { Invitation, InvitationLink, InvitationPreview } from '@/models/invitation'
import type { Workspace, WorkspaceRole } from '@/models/workspace'
import { api } from './api'

export const invitationService = {
  list: (workspaceId: number) => api.get<Invitation[]>(`/workspaces/${workspaceId}/invitations`),
  create: (workspaceId: number, email: string, role: WorkspaceRole) =>
    api.post<InvitationLink>(`/workspaces/${workspaceId}/invitations`, { email, role }),
  resend: (workspaceId: number, id: number) => api.post<InvitationLink>(`/workspaces/${workspaceId}/invitations/${id}/resend`),
  revoke: (workspaceId: number, id: number) => api.delete<void>(`/workspaces/${workspaceId}/invitations/${id}`),

  preview: (token: string) => api.get<InvitationPreview>(`/invitations/${encodeURIComponent(token)}`),
  accept: (token: string) => api.post<Workspace>(`/invitations/${encodeURIComponent(token)}/accept`),

  changeRole: (workspaceId: number, userId: string, role: WorkspaceRole) =>
    api.put<void>(`/workspaces/${workspaceId}/members/${userId}`, { role }),
  removeMember: (workspaceId: number, userId: string) => api.delete<void>(`/workspaces/${workspaceId}/members/${userId}`),
}
