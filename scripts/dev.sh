#!/usr/bin/env bash
# Sobe o Monetra inteiro em modo local: Supabase (Docker), migrations, API e site.
#
#   ./scripts/dev.sh          → site em http://localhost:5173
#   ./scripts/dev.sh --lan    → também acessível pelo celular na mesma rede Wi-Fi
#
# Ctrl+C encerra a API e o site. O Supabase continua rodando (pare com: npx supabase stop).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

LAN=false
[[ "${1:-}" == "--lan" ]] && LAN=true

step() { printf '\n\033[1;36m▶ %s\033[0m\n' "$1"; }

step "Verificando o Docker"
docker info >/dev/null 2>&1 || { echo "O Docker não está rodando. Abra o Docker Desktop e tente de novo."; exit 1; }

if [[ ! -f supabase/signing_keys.json ]]; then
  step "Gerando a chave que assina os logins locais (só na primeira vez)"
  npx --yes supabase gen signing-key --algorithm ES256 | python3 -c 'import json,sys; d=json.load(sys.stdin); json.dump(d if isinstance(d,list) else [d], sys.stdout, indent=2)' > supabase/signing_keys.json
fi

step "Subindo o Supabase local"
npx --yes supabase start >/dev/null
PUBLISHABLE_KEY="$(npx --yes supabase status -o json 2>/dev/null | python3 -c 'import json,sys; print(json.load(sys.stdin)["PUBLISHABLE_KEY"])')"

if [[ ! -f web/.env.local ]]; then
  printf 'VITE_SUPABASE_URL=http://127.0.0.1:54321\nVITE_SUPABASE_PUBLISHABLE_KEY=%s\n' "$PUBLISHABLE_KEY" > web/.env.local
fi

step "Aplicando as migrations"
MONETRA_DB_MIGRATOR='Host=127.0.0.1;Port=54322;Database=postgres;Username=monetra_migrator;Password=monetra_migrator_local;SSL Mode=Disable' \
  dotnet ef database update --project src/Monetra.Infra --startup-project src/Monetra.Infra 2>&1 | grep -vE "tools version|^Build|^$" || true

[[ -d web/node_modules ]] || { step "Instalando dependências do site"; (cd web && npm install --silent); }

VITE_ARGS=(--port 5173 --strictPort)
HOST_URL="http://localhost:5173"
if $LAN; then
  IP="$(ipconfig getifaddr en0 2>/dev/null || ipconfig getifaddr en1 2>/dev/null || hostname -I 2>/dev/null | awk '{print $1}')"
  [[ -n "$IP" ]] || { echo "Não consegui descobrir o IP desta máquina na rede."; exit 1; }
  # No celular, "127.0.0.1" seria o próprio celular: o site precisa falar com o Supabase pelo IP da rede.
  export VITE_SUPABASE_URL="http://$IP:54321"
  VITE_ARGS+=(--host 0.0.0.0)
  HOST_URL="http://$IP:5173"
fi

cleanup() { kill "${API_PID:-}" "${WEB_PID:-}" 2>/dev/null || true; }
trap cleanup EXIT INT TERM

step "Iniciando a API (http://localhost:5100)"
dotnet run --project src/Monetra.Api --launch-profile local > /tmp/monetra-api.log 2>&1 &
API_PID=$!
for _ in $(seq 1 90); do curl -sf http://localhost:5100/health >/dev/null && break; sleep 1; done
curl -sf http://localhost:5100/health >/dev/null || { echo "A API não subiu. Veja /tmp/monetra-api.log"; exit 1; }

step "Iniciando o site"
(cd web && npx vite "${VITE_ARGS[@]}") > /tmp/monetra-web.log 2>&1 &
WEB_PID=$!
sleep 3

cat <<EOF

  ✅ Monetra rodando

  Site ............ $HOST_URL
  E-mails (Mailpit)  http://127.0.0.1:54324   ← confirmação de cadastro e convites chegam aqui
  Banco (Studio) ... http://127.0.0.1:54323
  API (docs) ....... http://localhost:5100/scalar

  Logs: /tmp/monetra-api.log e /tmp/monetra-web.log
  Ctrl+C para parar a API e o site.
EOF

wait
