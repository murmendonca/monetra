# Publicação na VPS

O Monetra roda na mesma VPS (Hostinger) do Baby Chic, no endereço **https://monetra.lojababychic.com.br**:

- **Banco e login:** Supabase na nuvem.
- **Publicação:** GitHub Actions. O build e os testes rodam nas máquinas do GitHub; a VPS só recebe os arquivos por SSH, com o usuário `monetra-deploy`, que só pode gravar em `/var/www/monetra` e reiniciar a API.
- **Na VPS:** a API (.NET) roda como serviço do systemd em `127.0.0.1:5100`; o Nginx serve o site e repassa `/api/` para ela.

| Arquivo | Para quê |
|---|---|
| [`.github/workflows/deploy.yml`](../.github/workflows/deploy.yml) | build, testes, migrations e deploy a cada push na `main` |
| [`deploy/monetra-api.service`](../deploy/monetra-api.service) | serviço da API no systemd |
| [`deploy/nginx/monetra.conf`](../deploy/nginx/monetra.conf) | site + proxy da API no Nginx |
| [`deploy/monetra.env.example`](../deploy/monetra.env.example) | modelo da configuração secreta da API |

Os passos abaixo são feitos **uma vez**. Depois disso, publicar é só dar push na `main` (ou rodar o workflow **Deploy** à mão, na aba Actions).

## 1. Subdomínio ✅

Registro **A** `monetra` → `72.60.247.70` no DNS do `lojababychic.com.br` (painel da Hostinger).

## 2. Supabase ✅

Projeto em São Paulo com as roles `monetra_migrator`/`monetra_app` e o schema `monetra` (script no [README](../README.md#1-banco-supabase)). Em **Authentication → URL Configuration**:

- Site URL: `https://monetra.lojababychic.com.br`
- Redirect URLs: `https://monetra.lojababychic.com.br/**`

Connection strings no formato do .NET, pelo **Session pooler** (o usuário leva `.<project-ref>` no final):

```
Host=aws-1-sa-east-1.pooler.supabase.com;Port=5432;Database=postgres;Username=<role>.<project-ref>;Password=<senha>;SSL Mode=Require;Trust Server Certificate=true
```

## 3. VPS ✅ (serviço, Nginx e HTTPS)

- `/etc/monetra/monetra.env` preenchido a partir de [`deploy/monetra.env.example`](../deploy/monetra.env.example) (permissão 600, dono root).
- Serviço `monetra-api` instalado e habilitado ([`deploy/monetra-api.service`](../deploy/monetra-api.service)).
- Nginx com [`deploy/nginx/monetra.conf`](../deploy/nginx/monetra.conf) e certificado do certbot.

Chaves dos avisos (Web Push), uma vez: `npx web-push generate-vapid-keys` → `Push__PublicKey`, `Push__PrivateKey` e `Push__Subject` no `monetra.env`.

## 4. Usuário de deploy na VPS

No seu Mac, gere uma chave só para o deploy (sem senha) e pegue a "impressão digital" da VPS:

```bash
ssh-keygen -t ed25519 -C "monetra-deploy" -N "" -f ~/.ssh/monetra_deploy
cat ~/.ssh/monetra_deploy.pub          # chave pública: vai para a VPS
ssh-keyscan -t ed25519 72.60.247.70    # known_hosts: vai para o GitHub
```

Na VPS (como root), crie o usuário, autorize a chave pública e dê a ele as pastas do Monetra e o direito de reiniciar **só** a API:

```bash
useradd -m -s /bin/bash monetra-deploy
install -d -m 700 -o monetra-deploy -g monetra-deploy /home/monetra-deploy/.ssh
echo '<conteúdo de monetra_deploy.pub>' > /home/monetra-deploy/.ssh/authorized_keys
chown monetra-deploy:monetra-deploy /home/monetra-deploy/.ssh/authorized_keys && chmod 600 /home/monetra-deploy/.ssh/authorized_keys
chown -R monetra-deploy:monetra-deploy /var/www/monetra
echo 'monetra-deploy ALL=(root) NOPASSWD: /usr/bin/systemctl restart monetra-api' > /etc/sudoers.d/monetra-deploy
chmod 440 /etc/sudoers.d/monetra-deploy && visudo -c
```

Teste do Mac (deve responder `ok` sem pedir senha):

```bash
ssh -i ~/.ssh/monetra_deploy monetra-deploy@72.60.247.70 'echo ok'
```

A API continua rodando como `www-data`; o deploy grava os arquivos com permissão de leitura para todos (755/644), e o `monetra.env` com os segredos continua só do root.

## 5. GitHub

No repositório: **Settings → Environments → New environment** chamado `production`.

- Em **Deployment branches and tags**, escolha *Selected branches* e adicione `main` (só a `main` publica).
- **Environment secrets:**

  | Secret | Valor |
  |---|---|
  | `VPS_HOST` | `72.60.247.70` |
  | `VPS_USER` | `monetra-deploy` |
  | `VPS_SSH_KEY` | conteúdo inteiro de `~/.ssh/monetra_deploy` (a chave **privada**, com as linhas BEGIN/END) |
  | `VPS_KNOWN_HOSTS` | a linha que o `ssh-keyscan` mostrou |
  | `MONETRA_DB_MIGRATOR` | connection string do `monetra_migrator` |

Em **Settings → Secrets and variables → Actions → Variables** (são públicas, vão para o navegador):

| Variable | Valor |
|---|---|
| `VITE_SUPABASE_URL` | `https://<project-ref>.supabase.co` |
| `VITE_SUPABASE_PUBLISHABLE_KEY` | Publishable key do projeto |

O repositório é público, mas o workflow só roda em push na `main` (e à mão); pull requests de forks não recebem os segredos nem chegam à VPS.

## 6. Primeiro deploy e conferência

Na aba **Actions → Deploy → Run workflow** (ou um push na `main`). Depois:

```bash
curl -s http://127.0.0.1:5100/health        # na VPS: Healthy
sudo journalctl -u monetra-api -n 50        # logs da API
```

- Abra https://monetra.lojababychic.com.br, crie a conta e confirme pelo e-mail.
- Opcional: importe a planilha no banco da nuvem: `dotnet run --project src/Monetra.Importer -- --file "Planilha de gastos mensais.xlsx" --email <seu e-mail> --connection "<connection string do monetra_app>"`.
- No iPhone: Compartilhar → Adicionar à Tela de Início, depois ative os avisos em Configurações.

## Depois

- **Textos dos e-mails de login:** em **Supabase → Authentication → Email Templates**, cole [`supabase/templates/confirmation.html`](../supabase/templates/confirmation.html) em *Confirm signup* (assunto: `Confirme seu e-mail no Monetra`) e [`supabase/templates/recovery.html`](../supabase/templates/recovery.html) em *Reset password* (assunto: `Redefinir sua senha do Monetra`). O Supabase local já usa os mesmos arquivos.
- **E-mail (Resend):** cadastre `monetra.lojababychic.com.br` como domínio no Resend, crie os registros DNS que ele mostrar e use a mesma conta como SMTP em **Supabase → Authentication → SMTP** (confirmação de conta e esqueci minha senha). Sem isso, o Supabase manda poucos e-mails por hora.
- **Backup:** cron diário com `pg_dump` na VPS, como nos scripts de backup do Baby Chic; o plano Free do Supabase não deixa baixar os backups.
- **Voltar uma versão da API:** a anterior fica em `/var/www/monetra/api_previous`:
  `sudo rsync -a --delete /var/www/monetra/api_previous/ /var/www/monetra/api/ && sudo systemctl restart monetra-api`.
- **Domínio próprio no futuro:** troque o nome no Nginx/certbot, no Supabase, no `monetra.env` e na `url` do ambiente no workflow. Os dados continuam; no celular é preciso instalar o app de novo e reativar os avisos.
