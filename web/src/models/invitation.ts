import type { WorkspaceRole } from './workspace'

export interface Invitation {
  id: number
  email: string
  role: WorkspaceRole
  expiresAt: string
  invitedByName: string
  createdAt: string
}

export interface InvitationLink {
  id: number
  email: string
  role: WorkspaceRole
  expiresAt: string
  link: string
  emailSent: boolean
}

export interface InvitationPreview {
  workspaceName: string
  invitedByName: string
  email: string
  role: WorkspaceRole
  expiresAt: string
  valid: boolean
}
