import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { AuthLayout } from '@/components/layout/AuthLayout'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { PasswordField } from '@/components/ui/PasswordField'
import { useAuth } from '@/hooks/useAuth'
import { PasswordRules } from '@/components/ui/PasswordRules'
import { MIN_PASSWORD, passwordIsValid } from '@/lib/password'

/** Aberta pelo link do e-mail de "esqueci minha senha": o próprio link já deixa a pessoa logada para trocar a senha. */
export function ResetPasswordPage() {
  const { session, loading, updatePassword, signOut } = useAuth()
  const navigate = useNavigate()
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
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
      await updatePassword(password)
      const email = session?.user.email
      await signOut()
      navigate('/entrar', { replace: true, state: { email, passwordChanged: true } })
    } catch (err) {
      setError((err as Error).message)
      setSubmitting(false)
    }
  }

  if (loading) return null

  if (!session)
    return (
      <AuthLayout
        title="Link inválido ou expirado"
        subtitle="Peça um novo link para criar sua senha."
        footer={
          <Link to="/entrar" className="font-semibold text-brand-700 hover:underline">
            Voltar para o login
          </Link>
        }
      >
        <Link to="/esqueci-senha" className="flex min-h-11 w-full items-center justify-center rounded-lg bg-brand-700 px-4 text-sm font-semibold text-white hover:bg-brand-800">
          Pedir novo link
        </Link>
      </AuthLayout>
    )

  return (
    <AuthLayout title="Crie uma nova senha" subtitle={session.user.email ? `Para a conta ${session.user.email}.` : undefined}>
      <form onSubmit={handleSubmit} className="space-y-5">
        {error && <Alert>{error}</Alert>}
        <div>
          <PasswordField
            label="Nova senha"
            autoComplete="new-password"
            required
            autoFocus
            minLength={MIN_PASSWORD}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
          <PasswordRules password={password} />
        </div>
        <Button type="submit" loading={submitting} className="w-full">
          Salvar nova senha
        </Button>
      </form>
    </AuthLayout>
  )
}
