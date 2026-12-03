import type { Session } from '@supabase/supabase-js'
import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { queryClient } from '@/lib/queryClient'
import { disablePushOnThisDevice } from '@/hooks/usePushNotifications'
import { supabase } from '@/lib/supabase'

import { AuthContext, type AuthContextValue } from './authContext'

const authErrorMessages: Record<string, string> = {
  'Invalid login credentials': 'E-mail ou senha incorretos.',
  'Email not confirmed': 'Confirme seu e-mail antes de entrar. Verifique sua caixa de entrada.',
  'User already registered': 'Já existe uma conta com este e-mail.',
  'New password should be different from the old password.': 'A nova senha precisa ser diferente da atual.',
  'Auth session missing!': 'O link expirou ou já foi usado. Peça um novo.',
}

function translate(message: string) {
  return authErrorMessages[message] ?? message
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    supabase.auth.getSession().then(({ data }) => {
      setSession(data.session)
      setLoading(false)
    })

    const { data } = supabase.auth.onAuthStateChange((_event, newSession) => setSession(newSession))
    return () => data.subscription.unsubscribe()
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({
      session,
      loading,
      async signIn(email, password) {
        const { error } = await supabase.auth.signInWithPassword({ email, password })
        if (error) throw new Error(translate(error.message))
      },
      async signUp(email, password, redirectPath = '/') {
        const { data, error } = await supabase.auth.signUp({
          email,
          password,
          options: { emailRedirectTo: `${window.location.origin}${redirectPath}` },
        })
        if (error) throw new Error(translate(error.message))
        return { needsConfirmation: !data.session }
      },
      async requestPasswordReset(email) {
        const { error } = await supabase.auth.resetPasswordForEmail(email, { redirectTo: `${window.location.origin}/redefinir-senha` })
        if (error) throw new Error(translate(error.message))
      },
      async updatePassword(password) {
        const { error } = await supabase.auth.updateUser({ password })
        if (error) throw new Error(translate(error.message))
      },
      async signOut() {
        // Antes de perder o token: outra pessoa pode entrar neste aparelho e não deve receber os avisos desta conta.
        await disablePushOnThisDevice()
        await supabase.auth.signOut()
        queryClient.clear()
      },
    }),
    [session, loading],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
