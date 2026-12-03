import { useState, type FormEvent } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { AuthLayout } from '@/components/layout/AuthLayout'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { useAuth } from '@/hooks/useAuth'

export function ForgotPasswordPage() {
  const { requestPasswordReset } = useAuth()
  const state = useLocation().state as { email?: string } | null
  const [email, setEmail] = useState(state?.email ?? '')
  const [sent, setSent] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      await requestPasswordReset(email.trim())
      setSent(true)
    } catch (err) {
      setError((err as Error).message)
    } finally {
      setSubmitting(false)
    }
  }

  const back = (
    <Link to="/entrar" state={{ email }} className="font-semibold text-brand-700 hover:underline">
      Voltar para o login
    </Link>
  )

  if (sent)
    return (
      <AuthLayout
        title="Verifique seu e-mail"
        subtitle={
          <>
            Se existir uma conta com <strong className="font-semibold text-slate-900">{email}</strong>, você vai receber um link para criar uma nova senha.
          </>
        }
        footer={back}
      >
        <p className="rounded-lg bg-slate-50 px-4 py-3 text-sm text-slate-600">Não chegou em alguns minutos? Confira o spam ou tente de novo.</p>
      </AuthLayout>
    )

  return (
    <AuthLayout title="Esqueceu a senha?" subtitle="Informe seu e-mail e enviaremos um link para criar uma nova." footer={back}>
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
        <Button type="submit" loading={submitting} className="w-full">
          Enviar link
        </Button>
      </form>
    </AuthLayout>
  )
}
