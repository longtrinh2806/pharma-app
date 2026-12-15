# Pharma App

A drug-information platform for pharmacists and end users, built as **microservices** (.NET 10) with a React web UI. Users upload drug documents (PDF); the system turns them into vectors (RAG) and lets users **chat with an AI assistant** grounded in those documents.

> This is a monorepo. Each `pharma-*` folder is an independent component with its own Dockerfile / docker-compose and its own CI/CD workflow in [.github/workflows](.github/workflows).

---

## 1. Architecture overview

### Request flow and messaging

```mermaid
flowchart TB
    User([User]) --> CF[Cloudflare Tunnel] --> UI["Web UI<br/>React + Nginx"] --> GW["API Gateway<br/>YARP"]

    GW --> ID[Identity]
    GW --> DOC[Document]
    GW --> AI[AI Assistant]

    MQ@{ shape: das, label: "RabbitMQ" }
    NOTI[Notification]

    ID -- "IdentityUserRegisteredEvent" --> MQ
    DOC <-- "DocumentUploadedMessage" --> MQ
    MQ --> NOTI
```

The UI's Nginx proxies `/api/` to the Gateway. Document both publishes and consumes `DocumentUploadedMessage` (the RAG pipeline runs in its own consumer). Notification only consumes `IdentityUserRegisteredEvent`.

### Data ownership

Each service owns its own PostgreSQL schema. To save cost, all schemas currently live in **one PostgreSQL instance**.

```mermaid
flowchart LR
    ID[Identity] --> S1[("PostgreSQL<br/>schema: pharma_identity")]
    DOC[Document] --> S2[("PostgreSQL<br/>schema: pharma_document")]
    AI[AI Assistant] --> S3[("PostgreSQL<br/>schema: pharma_ai_assistant")]

    DOC --> MINIO[("MinIO<br/>PDF files")]
    DOC --> QD[("Qdrant<br/>vectors")]
    AI --> QD
```

Identity, Document and AI Assistant also share one Redis cache. Notification has no data store.

External dependencies of each service:

| Service | Depends on |
|---|---|
| Identity | Google Identity Services (ID token verification), MaxMind GeoIP (login location) |
| Document | OpenAI Embeddings, MinIO (PDF files), Qdrant (vectors) |
| AI Assistant | Ollama or OpenAI (LLM, chosen by `LLM_MODEL`), OpenAI Embeddings, Qdrant (RAG search) |
| Notification | Brevo SMTP (email delivery) |

**Key points:**

- **Single entry point.** Browsers only talk to the UI and the Gateway. Backend services run inside the Docker network `pharma-network` and are reached from the Internet only through the Cloudflare Tunnel. Note that the compose files still publish service ports (8080–8084) and infrastructure ports (5432, 6379, 5672/15672, 9000/9001, 6333/6334) on the host, so keep them closed in the host firewall.
- **Gateway authentication.** The Gateway validates the JWT: a request with an invalid or expired token is rejected with 401, while a request without an `Authorization` header is forwarded as is and each service's `[Authorize]` attributes decide access. It also applies CORS (`AllowedOrigins`) and rewrites `/api/{service}/...` to `/api/...` before forwarding.
- **Each service owns its data.** To save cost, all services currently share one PostgreSQL instance, but each uses its own schema (`pharma_identity`, `pharma_document`, `pharma_ai_assistant`). Services must not read another service's schema, which keeps the option open to move a service to its own database later.
- **Communication.** Services communicate synchronously over HTTP (through the Gateway) and asynchronously over **RabbitMQ** (MassTransit).
- **Clean Architecture** inside each service: `API → Application → Domain ← Infrastructure`, using MediatR (CQRS), FluentValidation and EF Core.
- **Shared code** (repositories, unit of work, JWT, caching, encryption, embeddings, etc.) lives in [pharma-shared-kernel](pharma-shared-kernel) and is published as NuGet packages to GitHub Packages.

---

## 2. Components

| Component | Folder | Port | Responsibility |
|---|---|---|---|
| Web UI | [pharma-ui-web](pharma-ui-web) | 80 (Nginx) | React 19 + Vite + Tailwind v4 + TanStack Query. Features: `auth`, `user`, `documents`, `conversation`. |
| API Gateway | [pharma-api-gateway](pharma-api-gateway) | 8082 | YARP reverse proxy. Routes `/api/identity`, `/api/document` and `/api/ai` to the matching service. Validates JWTs and applies CORS. Allows uploads up to 500 MB for the document service. |
| Identity | [pharma-identity-service](pharma-identity-service) | 8080 | Registration and login (email + password, Google), RSA-signed JWT, refresh tokens, email OTP, TOTP 2FA, user profile, login history (GeoIP). |
| Document | [pharma-document-service](pharma-document-service) | 8083 | Uploads drug documents, stores files in MinIO, runs the RAG pipeline asynchronously (extract text → chunk → embed → store in Qdrant). |
| AI Assistant | [pharma-ai-assistant-service](pharma-ai-assistant-service) | 8084 | Multi-turn conversations, SSE streaming, tool-calling agent (`search_drug`, `list_drug_classes`, both backed by Qdrant), history summarization. |
| Notification | [pharma-notification-service](pharma-notification-service) | 8081 | RabbitMQ consumer that sends the registration OTP email through Brevo SMTP. |
| Shared Kernel | [pharma-shared-kernel](pharma-shared-kernel) | n/a | Shared libraries: Domain, Application, Infrastructure, Presentation. |
| Orchestration | [pharma-orchestration](pharma-orchestration) | n/a | .NET Aspire AppHost for running services during local development. |
| Infrastructure | [infrastructure](infrastructure) | n/a | Docker Compose for Postgres, Redis, RabbitMQ, MinIO, Qdrant and the Cloudflare Tunnel. |

---

## 3. Main flows

### 3.1 Registration and email verification

```mermaid
sequenceDiagram
    actor U as User
    participant UI as Web UI
    participant GW as Gateway
    participant ID as Identity
    participant R as Redis
    participant DB as PostgreSQL
    participant MQ as RabbitMQ
    participant N as Notification

    U->>UI: Sign up
    UI->>GW: POST /api/identity/...
    GW->>ID: Forward
    ID->>R: Cache pending user + OTP (with expiry)
    ID->>MQ: Publish IdentityUserRegisteredEvent (TTL = OTP lifetime)
    ID-->>UI: 200 OK
    MQ-->>N: Consume
    N-->>U: Send OTP email (Brevo SMTP)
    U->>UI: Enter OTP
    UI->>GW: POST /api/identity/...
    GW->>ID: Forward
    ID->>R: Check OTP, read pending user
    ID->>DB: Create user
```

The user is written to the database only after the OTP is verified. Resending the OTP publishes the same event again.

Google sign-in uses **Google Identity Services (ID token flow)**: the UI obtains an ID token from Google and sends it to Identity, which verifies the token and issues its own JWT. No client secret or redirect URI is needed, only the OAuth Web Client ID.

### 3.2 Document upload and RAG processing

```mermaid
sequenceDiagram
    actor U as User
    participant DOC as Document API
    participant DB as PostgreSQL
    participant S3 as MinIO
    participant MQ as RabbitMQ
    participant C as Consumer
    participant EMB as OpenAI Embeddings
    participant QD as Qdrant

    U->>DOC: Upload PDF
    DOC->>DB: Reject if the file name already exists in this drug class
    DOC->>S3: Store file
    DOC->>DB: Insert record (Status = Pending)
    DOC->>MQ: Publish DocumentUploadedMessage
    DOC-->>U: 200 OK (Pending)
    MQ-->>C: Consume
    C->>S3: Read PDF
    C->>C: Extract text, split into chunks
    C->>EMB: Create embeddings
    C->>QD: Store vectors
    C->>DB: Update status
```

The upload request returns immediately; processing runs in the background.

### 3.3 Chat with the AI assistant

```mermaid
sequenceDiagram
    actor U as User
    participant AI as AI Assistant
    participant LLM as LLM (Ollama / OpenAI)
    participant EMB as OpenAI Embeddings
    participant QD as Qdrant

    U->>AI: Send question (opens SSE stream)
    loop Up to LLM_MAX_TURNS turns (default 10)
        AI->>LLM: Conversation + tool definitions
        LLM-->>AI: Text / tool call request
        opt search_drug tool
            AI->>EMB: Embed the query
            AI->>QD: Nearest-vector search
        end
        opt list_drug_classes tool
            AI->>QD: List collections
        end
        AI-->>U: Stream thinking/text chunks
    end
    AI-->>U: Done
```

---

## 4. Tech stack

| Area | Technologies |
|---|---|
| Backend | .NET 10, ASP.NET Core, EF Core, MediatR, FluentValidation, MassTransit, YARP |
| Frontend | React 19, TypeScript, Vite 7, Tailwind CSS v4, React Router 7, TanStack Query |
| Data | PostgreSQL (separate read/write connection strings), Redis (cache), Qdrant (vectors), MinIO (object storage) |
| Messaging | RabbitMQ |
| AI | Ollama or OpenAI (LLM), OpenAI Embeddings, `ILlmAdapter` abstraction: a model name starting with `gpt-` uses OpenAI, anything else uses Ollama |
| Auth | RSA JWT, refresh token (cookie), Google Identity Services, TOTP 2FA |
| Operations | Docker, Docker Compose, GitHub Actions (self-hosted runner), Cloudflare Tunnel |

---

## 5. Running locally

**Prerequisites:** .NET SDK 10, Docker, Node.js.

1. **Start the infrastructure**

   ```powershell
   cd infrastructure\infra
   copy .env.example .env      # fill in usernames/passwords, then:
   docker compose up -d postgres redis rabbitmq
   ```

   Also start `minio` and `qdrant` if you run the document or AI assistant service.
2. **Use the shared kernel from source** (no NuGet feed needed): in each service folder, create a `local.props` (git-ignored) that sets `UseLocalSharedKernel` to `true`. Copy [pharma-identity-service/local.props.example](pharma-identity-service/local.props.example) into the other service folders, because only identity has the example file. Alternatively build with `-p:UseLocalSharedKernel=true`.
3. **Run a service** (identity as an example). Environment variables are defined in `Properties/launchSettings.json`:

   ```powershell
   dotnet run --project pharma-identity-service\Pharma.Identity.API --launch-profile http
   ```

   API docs (Scalar) are served at `http://localhost:8080/scalar/v1`.
4. **Run the UI**

   ```powershell
   cd pharma-ui-web
   # .env is committed; put your own values (e.g. VITE_GOOGLE_CLIENT_ID) in .env.local
   npm install
   npm run dev                 # http://localhost:5173
   ```

You can also use **.NET Aspire** to start several services at once; see [pharma-orchestration/README.md](pharma-orchestration/README.md). The AppHost currently starts only the .NET projects: its Postgres/Redis/RabbitMQ containers are commented out, so start the infrastructure with Docker Compose first.

### Environment variables

The full list of keys (names only, no values) is in [api.env.example](api.env.example): DB/Redis/RabbitMQ connections, JWT, encryption, `GOOGLE_CLIENT_ID`, MinIO, Qdrant, OpenAI/Ollama and SMTP settings.

Optional keys that are not in the template (the code falls back to defaults):

| Key | Service | Default |
|---|---|---|
| `LLM_MAX_TURNS` | AI Assistant | `10` |
| `LLM_SYSTEM_PROMPT` | AI Assistant | built-in prompt |
| `RAG_RELEVANCE_THRESHOLD` | AI Assistant | `0.5` |
| `JWT_REFRESH_TOKEN_COOKIE_PATH` | Identity | `/api/identity/authentication/` |

---

## 6. CI/CD and deployment

- Each service has its own workflow in [.github/workflows](.github/workflows) that runs only when that service's folder changes (path filters).
- Pipeline: a **validate** job on GitHub-hosted `ubuntu-latest` (restore → build → test; tests run only if the service has a test project; the UI runs lint → build), then a **deploy** job on a **self-hosted runner** (build Docker image → `docker compose up -d`).
- Pull requests to `develop` run only the validate job. Deployments happen on push to `develop`.
- The self-hosted runners are defined in [infrastructure/agents/docker-compose.yml](infrastructure/agents/docker-compose.yml): three ephemeral runners with labels `self-hosted, docker, linux` that share the host's Docker socket. Copy `.env.example` to `.env`, set `ACCESS_TOKEN` (a GitHub PAT with `repo` scope), then run `docker compose up -d`.
- Sensitive configuration lives in **GitHub Secrets** and is never committed:

| Secret | Purpose |
|---|---|
| `NUGET_CONFIG` | Contents of `nuget.config` (GitHub Packages feed) used to restore `Pharma.SharedKernel.*` |
| `API_ENV` | All service environment variables, written to `.env.api` at deploy time (template: [api.env.example](api.env.example)) |
| `GEOIPUPDATE_LICENSE_KEY` | MaxMind license key used to download the GeoIP database for identity-service |

- **Shared kernel** packages are published by [shared-kernel-publish.yml](.github/workflows/shared-kernel-publish.yml) when `pharma-shared-kernel/**` changes on `develop`. Bump `<Version>` in the changed project's `.csproj` first: the push uses `--skip-duplicate`, so an unchanged version is silently not published. A new package version must be published before services that reference it can restore.
- **Internet access** goes through the Cloudflare Tunnel (`pharma-cloudflared`). The `pharma-ui-web` and `pharma-cloudflared` containers must share the `pharma-network` Docker network.

---

## 7. Repository layout

```
pharma-app/
├── pharma-ui-web/                 # React SPA
├── pharma-api-gateway/            # YARP reverse proxy
├── pharma-identity-service/       # Authentication and users
├── pharma-document-service/       # Drug documents + RAG pipeline
├── pharma-ai-assistant-service/   # Chat + agent + RAG query
├── pharma-notification-service/   # Email delivery via RabbitMQ
├── pharma-shared-kernel/          # Shared libraries (NuGet)
├── pharma-orchestration/          # .NET Aspire AppHost
├── infrastructure/
│   ├── infra/                     # Postgres, Redis, RabbitMQ, MinIO, Qdrant, Cloudflare Tunnel
│   └── agents/                    # Self-hosted GitHub Actions runners
├── pharma-document/               # Design notes and plans (Markdown)
├── KeyGenerationHelper/           # JWT/encryption key generator
└── .github/workflows/             # CI/CD
```

Each backend service follows the `*.API / *.Application / *.Domain / *.Infrastructure` layout.

---

## 8. Security notes

- Never commit real secrets. The committed `launchSettings.json` files and [infrastructure/infra/.env.example](infrastructure/infra/.env.example) currently contain real values (database, RabbitMQ, MinIO and Qdrant passwords, JWT and encryption keys, the Brevo SMTP password). Use them for local development only, use separate secrets for real environments, and rotate any value that has been pushed to a remote.
- `GOOGLE_CLIENT_ID` is not a secret, but the Google OAuth client must list the correct **Authorized JavaScript origins** for every domain you serve the UI from.
