export type WorkspaceRole = 'Viewer' | 'Editor' | 'Owner'

export const workspaceRoleLabel: Record<WorkspaceRole, string> = {
  Owner: 'Dono',
  Editor: 'Editor',
  Viewer: 'Leitor',
}

export interface Workspace {
  id: number
  name: string
  role: WorkspaceRole
  memberCount: number
}

export interface WorkspaceMember {
  userId: string
  displayName: string
  email: string
  role: WorkspaceRole
  joinedAt: string
}
