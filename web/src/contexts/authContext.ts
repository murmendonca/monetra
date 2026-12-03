import type { Session } from '@supabase/supabase-js'
import { createContext } from 'react'

export interface AuthContextValue {
  session: Session | null
  loading: boolean
  signIn: (email: string, password: string) => Promise<void>
  signUp: (email: string, password: string, redirectPath?: string) => Promise<{ needsConfirmation: boolean }>
  signOut: () => Promise<void>
  /** Envia o e-mail com o link para criar uma nova senha. */
  requestPasswordReset: (email: string) => Promise<void>
  /** Troca a senha de quem abriu o link do e-mail (a sessão vem do próprio link). */
  updatePassword: (password: string) => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)
