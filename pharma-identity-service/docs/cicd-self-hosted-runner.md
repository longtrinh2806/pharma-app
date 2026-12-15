# CI/CD for `develop` on Windows Server

## What changed

- CI now builds PRs targeting `develop` with `.NET 10`.
- CD now runs on a `self-hosted` GitHub Actions runner on this server.
- Deployment publishes the API, swaps the release folder, and restarts a Windows service.
- A local fallback for `Pharma.ServiceDefaults` was added so this repo can build even when the sibling `pharma-orchestration` project is missing.

## Expected flow

1. A pull request is merged into `develop`.
2. GitHub emits a `push` event for `develop`.
3. The workflow `.github/workflows/deploy.yml` runs on the runner installed on this server.
4. The runner checks out the latest code, publishes the API, and runs `scripts/deploy.ps1`.
5. The service `PharmaIdentityService` restarts from `D:\services\pharma-identity-service\current`.

## One-time server setup

### 1. Install the GitHub Actions runner on this server

Create a dedicated folder such as `D:\actions-runner`, then from GitHub:

1. Open the repository.
2. Go to `Settings` -> `Actions` -> `Runners` -> `New self-hosted runner`.
3. Choose `Windows`.
4. Follow the generated commands on the server.
5. Add a custom label named `identity-server`.
6. Install the runner as a service so it always stays online.

The runner service is the local agent that pulls and deploys new code for this server.

### 2. Prepare app directories

Create these folders:

- `D:\services\pharma-identity-service\releases`
- `D:\services\pharma-identity-service\current`

### 3. Configure environment variables on the server

Set machine-level values for at least:

- `ASPNETCORE_ENVIRONMENT`
- `DB_CONNECTION_STRING`
- `READONLY_DB_CONNECTION_STRING`
- `REDIS_CONNECTION_STRING`
- `RABBITMQ_CONNECTION_STRING`
- `JWT_PRIVATE_KEY` (base64-encoded PEM; signs tokens — this service only)
- `JWT_PUBLIC_KEY` (base64-encoded PEM; verifies tokens)
- `JWT_ISSUER`
- `JWT_AUDIENCE`
- `JWT_ACCESS_TOKEN_EXPIRATION_MINUTES`
- `JWT_REFRESH_TOKEN_EXPIRATION_DAYS`
- `ENCRYPTION_KEY`
- `ENCRYPTION_IV`
- `DEFAULT_CACHE_EXPIRATION_MINUTES`

Restart the service or the machine after changing machine-level environment variables.

### 4. First publish and install the Windows service

Run once on the server from the repo root:

```powershell
dotnet publish .\Pharma.Identity.API\Pharma.Identity.API.csproj -c Release -o D:\services\pharma-identity-service\current
.\scripts\install-windows-service.ps1
Start-Service PharmaIdentityService
```

### 5. Open the firewall port if needed

If clients connect directly to this server, allow inbound TCP `8080`.

## Notes

- The deploy workflow now verifies `http://127.0.0.1:8080/health`.
- `api/health` is protected by `[Authorize]`, so it is not suitable for anonymous deployment checks.
- The old SSH-to-EC2 flow is no longer used by the current workflow.
