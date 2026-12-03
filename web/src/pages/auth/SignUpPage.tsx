import { useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { AuthLayout } from '@/components/layout/AuthLayout'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { PasswordField } from '@/components/ui/PasswordField'
import { PasswordRules } from '@/components/ui/PasswordRules'
import { TextField } from '@/components/ui/TextField'
import { useAuth } from '@/hooks/useAuth'
import { MIN_PASSWORD, passwordIsValid } from '@/lib/password'

export function SignUpPage() {
  const { signUp } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const state = location.state as { from?: string; email?: string } | null
  const from = state?.from ?? '/'
  const [email, setEmail] = useState(state?.email ?? '')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [done, setDone] = useState(false)
  const [submitting, setSubmitting] = useState(false)

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setError(null)
    if (!passwordIsValid(password)) {
      setError(`A senha precisa ter pelo menos ${MIN_PASSWORD} caracteres, com letras e números.`)
      return
    }
    setSubmitting(true)
    try {
      const { needsConfirmation } = await signUp(email.trim(), password, from)
      if (needsConfirmation) setDone(true)
      else navigate(from, { replace: true })
    } catch (err) {
      setError((err as Error).message)
    } finally {
      setSubmitting(false)
    }
  }

  if (done)
    return (
      <AuthLayout
        title="Confirme seu e-mail"
        subtitle={
          <>
            Enviamos um link para <strong className="font-semibold text-slate-900">{email}</strong>. Abra o e-mail e toque no link para ativar a conta.
          </>
        }
        footer={
          <Link to="/entrar" state={{ email }} className="font-semibold text-brand-700 hover:underline">
            Voltar para o login
          </Link>
        }
      >
        <p className="rounded-lg bg-slate-50 px-4 py-3 text-sm text-slate-600">Não chegou? Confira a caixa de spam ou lixo eletrônico. O link vale por 24 horas.</p>
      </AuthLayout>
    )

  return (
    <AuthLayout
      title="Crie sua conta"
      subtitle="Grátis. Leva menos de um minuto."
      footer={
        <>
          Já tem conta?{' '}
          <Link to="/entrar" state={state} className="font-semibold text-brand-700 hover:underline">
            Entrar
          </Link>
        </>
      }
    >
      <form onSubmit={handleSubmit} className="space-y-5">
        {error && <Alert>{error}</Alert>}
        <TextField
          label="E-mail"
          type="email"
          autoComplete="email"
          inputMode="email"
          placeholder="voce@exemplo.com"
          required
          autoFocus
          value={email}
          onChange={(e) => setEmail(e.target.value)}
        />
        <div>
          <PasswordField label="Senha" autoComplete="new-password" required minLength={MIN_PASSWORD} value={password} onChange={(e) => setPassword(e.target.value)} />
          <PasswordRules password={password} />
        </div>
        <Button type="submit" loading={submitting} className="w-full">
          Criar conta
        </Button>
      </form>
    </AuthLayout>
  )
}
