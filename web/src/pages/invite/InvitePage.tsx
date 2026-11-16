import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { AuthLayout } from '@/components/layout/AuthLayout'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { useAuth } from '@/hooks/useAuth'
import { meQueryKey } from '@/hooks/useMe'
import { writeActiveWorkspaceId } from '@/lib/activeWorkspace'
import { formatDate } from '@/lib/format'
import { workspaceRoleLabel } from '@/models/workspace'
import { invitationService } from '@/services/invitationService'

/** Página do link do convite: funciona logado ou não. */
export function InvitePage() {
  const { token = '' } = useParams()
  const { session, loading, signOut } = useAuth()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const preview = useQuery({ queryKey: ['invitation', token], queryFn: () => invitationService.preview(token), retry: false })

  const accept = useMutation({
    mutationFn: () => invitationService.accept(token),
    onSuccess: async (workspace) => {
      writeActiveWorkspaceId(workspace.id)
      await queryClient.invalidateQueries({ queryKey: meQueryKey })
      navigate('/', { replace: true })
    },
  })

  if (preview.isLoading || loading)
    return (
      <AuthLayout title="Convite">
        <p className="text-sm text-slate-500">Carregando…</p>
      </AuthLayout>
    )

  const data = preview.data
  if (!data || !data.valid)
    return (
      <AuthLayout title="Convite indisponível">
        <Alert>{preview.error?.message ?? 'Este convite não é válido ou já expirou. Peça um novo convite.'}</Alert>
        <p className="mt-6 text-center text-sm">
          <Link to="/" className="font-semibold text-brand-700 hover:underline">
            Ir para o Monetra
          </Link>
        </p>
      </AuthLayout>
    )

  const here = `/convite/${token}`
  const sessionEmail = session?.user.email?.toLowerCase()
  const wrongAccount = session && sessionEmail !== data.email

  return (
    <AuthLayout title={`Convite para "${data.workspaceName}"`}>
      <p className="text-sm text-slate-700">
        <strong>{data.invitedByName}</strong> convidou <strong>{data.email}</strong> para participar do espaço como{' '}
        <strong>{workspaceRoleLabel[data.role].toLowerCase()}</strong>.
      </p>
      <p className="mt-1 text-xs text-slate-500">Válido até {formatDate(data.expiresAt.slice(0, 10))}.</p>

      <div className="mt-6 space-y-3">
        {accept.error && <Alert>{accept.error.message}</Alert>}

        {!session && (
          <>
            <Link
              to="/cadastro"
              state={{ from: here, email: data.email }}
              className="flex min-h-11 w-full items-center justify-center rounded-lg bg-brand-700 px-4 text-sm font-semibold text-white hover:bg-brand-800"
            >
              Criar conta e aceitar
            </Link>
            <Link
              to="/entrar"
              state={{ from: here, email: data.email }}
              className="flex min-h-11 w-full items-center justify-center rounded-lg px-4 text-sm font-semibold text-slate-800 ring-1 ring-slate-300 hover:bg-slate-50"
            >
              Já tenho conta
            </Link>
          </>
        )}

        {wrongAccount && (
          <>
            <Alert tone="info">
              Você está conectado como {session.user.email}. Este convite é para {data.email}.
            </Alert>
            <Button variant="secondary" className="w-full" onClick={() => signOut()}>
              Sair e entrar com {data.email}
            </Button>
          </>
        )}

        {session && !wrongAccount && (
          <Button className="w-full" loading={accept.isPending} onClick={() => accept.mutate()}>
            Aceitar convite
          </Button>
        )}
      </div>
    </AuthLayout>
  )
}
