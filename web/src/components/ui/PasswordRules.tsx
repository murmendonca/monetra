import { MIN_PASSWORD } from '@/lib/password'
import { CheckIcon } from './icons'

/** Regras mostradas enquanto a pessoa digita: ficam verdes quando atendidas. */
export function PasswordRules({ password }: { password: string }) {
  const rules = [
    { ok: password.length >= MIN_PASSWORD, label: `${MIN_PASSWORD} caracteres ou mais` },
    { ok: /[a-zA-Z]/.test(password) && /\d/.test(password), label: 'Letras e números' },
  ]
  return (
    <ul className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-xs" aria-label="Requisitos da senha">
      {rules.map((r) => (
        <li key={r.label} className={`flex items-center gap-1 ${r.ok ? 'text-emerald-700' : 'text-slate-500'}`}>
          <CheckIcon className={`size-3.5 ${r.ok ? '' : 'opacity-30'}`} />
          {r.label}
        </li>
      ))}
    </ul>
  )
}
