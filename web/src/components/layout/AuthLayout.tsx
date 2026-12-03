import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { CheckIcon } from '@/components/ui/icons'
import { Logo } from '@/components/ui/Logo'

const YEAR = new Date().getFullYear()

const highlights = [
  'Veja num relance o que vence, o que está atrasado e o que já foi pago.',
  'Fixos, parcelas e faturas de cartão entram sozinhos em cada mês.',
  'Divida o controle com a família, cada um com o seu acesso.',
]

/** Telas de entrar, criar conta, senha e convite: painel da marca à esquerda (desktop) e o formulário à direita. */
export function AuthLayout({ title, subtitle, children, footer }: { title: string; subtitle?: ReactNode; children: ReactNode; footer?: ReactNode }) {
  return (
    <div className="flex min-h-dvh bg-white">
      <aside className="relative hidden w-[44%] max-w-xl flex-col justify-between overflow-hidden bg-brand-800 p-10 text-white lg:flex xl:p-14">
        {/* Fundo: degradê e círculos suaves, sem imagens externas. */}
        <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(120%_80%_at_0%_0%,var(--color-brand-600)_0%,transparent_60%)]" />
        <div aria-hidden="true" className="pointer-events-none absolute -right-24 -bottom-24 size-96 rounded-full border-[48px] border-white/5" />
        <div aria-hidden="true" className="pointer-events-none absolute top-1/3 -right-10 size-40 rounded-full border-[24px] border-white/5" />

        <Link to="/" className="relative w-fit rounded-lg focus-visible:outline-white">
          <Logo tone="light" size="md" />
        </Link>

        <div className="relative">
          <h2 className="max-w-md text-3xl leading-tight font-bold tracking-tight xl:text-4xl">Suas contas do mês, organizadas e sem surpresa.</h2>
          <ul className="mt-8 space-y-4">
            {highlights.map((text) => (
              <li key={text} className="flex gap-3 text-[15px] leading-relaxed text-brand-50/90">
                <span className="mt-0.5 flex size-6 shrink-0 items-center justify-center rounded-full bg-white/15">
                  <CheckIcon className="size-3.5" />
                </span>
                {text}
              </li>
            ))}
          </ul>

          {/* Prévia ilustrativa do resumo do mês. */}
          <div aria-hidden="true" className="mt-10 max-w-sm rounded-2xl bg-white/10 p-5 ring-1 ring-white/15 backdrop-blur-sm">
            <p className="text-xs font-medium text-brand-100">A pagar este mês</p>
            <p className="mt-1 text-2xl font-bold tabular-nums">R$ 2.480,00</p>
            <div className="mt-3 flex h-1.5 overflow-hidden rounded-full bg-white/15">
              <div className="w-[62%] bg-emerald-300" />
            </div>
            <p className="mt-2 text-xs text-brand-100">62% pago · nada atrasado</p>
          </div>
        </div>

        <p className="relative text-xs text-brand-100/70">© {YEAR} Monetra</p>
      </aside>

      <main className="flex flex-1 flex-col px-5 py-8 sm:px-10">
        <Link to="/" className="w-fit rounded-lg lg:hidden">
          <Logo size="sm" />
        </Link>
        <div className="flex flex-1 justify-center pt-12 pb-10 sm:items-center sm:py-10">
          <div className="w-full max-w-sm">
            <h1 className="text-2xl font-bold tracking-tight text-slate-900">{title}</h1>
            {subtitle && <p className="mt-1.5 text-[15px] text-slate-500">{subtitle}</p>}
            <div className="mt-8">{children}</div>
            {footer && <div className="mt-8 border-t border-slate-100 pt-6 text-center text-sm text-slate-600">{footer}</div>}
          </div>
        </div>
      </main>
    </div>
  )
}
