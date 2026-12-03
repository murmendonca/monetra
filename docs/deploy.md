# Publicação na VPS

O Monetra roda na mesma VPS (Hostinger) do Baby Chic, no endereço **https://monetra.lojababychic.com.br**:

- **Banco e login:** Supabase na nuvem.
- **Código:** GitHub; o pipeline fica no Azure DevOps e o deploy é feito pelo agente da própria VPS (`VPS-Production-Pool`), no mesmo esquema do Baby Chic.
- **Na VPS:** a API (.NET) roda como serviço do systemd em `127.0.0.1:5100`; o Nginx serve o site e repassa `/api/` para ela.

| Arquivo | Para quê |
|---|---|
| [`azure-pipelines.yml`](../azure-pipelines.yml) | build, testes, migrations e deploy a cada push na `main` |
| [`deploy/monetra-api.service`](../deploy/monetra-api.service) | serviço da API no systemd |
| [`deploy/nginx/monetra.conf`](../deploy/nginx/monetra.conf) | site + proxy da API no Nginx |
| [`deploy/monetra.env.example`](../deploy/monetra.env.example) | modelo da configuração secreta da API |

Os passos abaixo são feitos **uma vez**. Depois disso, publicar é só dar push na `main`.

## 1. Subdomínio ✅

Registro **A** `monetra` → `72.60.247.70` no DNS do `lojababychic.com.br` (painel da Hostinger).

## 2. Supabase ✅

Projeto em São Paulo com as roles `monetra_migrator`/`monetra_app` e o schema `monetra` (script no [README](../README.md#1-banco-supabase)). Confira em **Authentication → URL Configuration**:

- Site URL: `https://monetra.lojababychic.com.br`
- Redirect URLs: `https://monetra.lojababychic.com.br/**`

## 3. VPS (por SSH)

```bash
# Porta livre para a API? (não pode aparecer nada na 5100)
sudo ss -tlnp | grep 5100

# Runtime do ASP.NET Core 10 (se o Baby Chic já usa .NET 10, já está instalado)
dotnet --list-runtimes

# Pastas
sudo mkdir -p /var/www/monetra/api /var/www/monetra/web /var/www/monetra/migrations /etc/monetra
```

### Configuração secreta da API

Copie o modelo [`deploy/monetra.env.example`](../deploy/monetra.env.example) e preencha (connection string do `monetra_app` pelo **Session pooler**, URL do Supabase, chaves do Resend e do Web Push):

```bash
sudo install -m 600 -o root -g root /dev/null /etc/monetra/monetra.env
sudo nano /etc/monetra/monetra.env
```

Chaves dos avisos (rode no seu computador, uma vez): `npx web-push generate-vapid-keys`.

### Serviço da API

```bash
sudo nano /etc/systemd/system/monetra-api.service   # conteúdo de deploy/monetra-api.service
which dotnet                                         # ajuste o ExecStart se não for /usr/bin/dotnet
sudo systemctl daemon-reload
sudo systemctl enable monetra-api                    # só habilita; o primeiro deploy inicia
```

O agente da VPS precisa reiniciar esse serviço com `sudo` sem senha, como já faz com o `babychic-api`.

### Nginx e HTTPS

```bash
sudo nano /etc/nginx/sites-available/monetra        # conteúdo de deploy/nginx/monetra.conf
sudo ln -s /etc/nginx/sites-available/monetra /etc/nginx/sites-enabled/monetra
sudo nginx -t && sudo systemctl reload nginx
sudo certbot --nginx -d monetra.lojababychic.com.br
```

O certificado é só do subdomínio; o da loja não muda.

## 4. Azure DevOps

1. **Pipelines → Library → + Variable group** chamado `monetra-producao`, com:

   | Variável | Valor | Secreta? |
   |---|---|---|
   | `VITE_SUPABASE_URL` | `https://<project-ref>.supabase.co` | não (vai para o navegador) |
   | `VITE_SUPABASE_PUBLISHABLE_KEY` | Publishable key do projeto | não (vai para o navegador) |
   | `MonetraDbMigrator` | connection string do `monetra_migrator` (Session pooler) | **sim** (cadeado) |

2. **Pipelines → New pipeline → GitHub**: autorize o app *Azure Pipelines* só no repositório `monetra` e escolha *Existing Azure Pipelines YAML file* → `/azure-pipelines.yml`.
3. Na primeira execução, autorize o uso do grupo `monetra-producao` e do pool `VPS-Production-Pool` quando o Azure pedir.

O pipeline ignora pull requests (`pr: none`): o repositório é público e o agente roda dentro da VPS.

## 5. Primeiro deploy e conferência

O push na `main` dispara o pipeline. Depois:

```bash
curl -s http://127.0.0.1:5100/health        # na VPS: Healthy
sudo journalctl -u monetra-api -n 50        # logs da API
```

- Abra https://monetra.lojababychic.com.br, crie a conta e confirme pelo e-mail.
- Opcional: importe a planilha no banco da nuvem: `dotnet run --project src/Monetra.Importer -- --file "Planilha de gastos mensais.xlsx" --email <seu e-mail> --connection "<connection string do monetra_app>"`.
- No iPhone: Compartilhar → Adicionar à Tela de Início, depois ative os avisos em Configurações.

## Depois

- **E-mail (Resend):** cadastre `monetra.lojababychic.com.br` como domínio no Resend, crie os registros DNS que ele mostrar e use a mesma conta como SMTP em **Supabase → Authentication → SMTP** (confirmação de conta e esqueci minha senha). Sem isso, o Supabase manda poucos e-mails por hora.
- **Backup:** cron diário com `pg_dump` na VPS, como nos scripts de backup do Baby Chic; o plano Free do Supabase não deixa baixar os backups.
- **Voltar uma versão da API:** a anterior fica em `/var/www/monetra/api_previous`:
  `sudo rsync -a --delete /var/www/monetra/api_previous/ /var/www/monetra/api/ && sudo systemctl restart monetra-api`.
- **Domínio próprio no futuro:** troque o nome no Nginx/certbot, no Supabase e no `monetra.env`. Os dados continuam; no celular é preciso instalar o app de novo e reativar os avisos.
