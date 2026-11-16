import type { Workspace } from './workspace'

export interface Me {
  userId: string
  email: string
  displayName: string
  workspaces: Workspace[]
}
