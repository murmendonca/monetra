import { createContext } from 'react'
import type { Me } from '@/models/me'
import type { Workspace } from '@/models/workspace'

export interface WorkspaceContextValue {
  me: Me
  workspaces: Workspace[]
  active: Workspace
  setActiveId: (id: number) => void
}

export const WorkspaceContext = createContext<WorkspaceContextValue | null>(null)
