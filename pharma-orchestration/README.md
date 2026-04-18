# Pharma App Orchestration 🚀

This project provides centralized development orchestration for the Pharma microservices ecosystem using **.NET Aspire**. It automates the lifecycle of infrastructure containers (Postgres, Redis, RabbitMQ) and simplifies service discovery for local development.

## 🏗️ Architecture

The orchestration consists of two primary projects:
- **Pharma.AppHost**: The startup project that handles container management, service discovery, and environment variable injection.
- **Pharma.ServiceDefaults**: Shared configurations for telemetry, health checks, and service discovery used by all microservices.

## ✨ Features

- **Automated Infrastructure**: No need to manually run `docker-compose`. Running the AppHost automatically starts:
  - **PostgreSQL**: With a persistent data volume.
  - **Redis**: For distributed caching.
  - **RabbitMQ**: For asynchronous messaging.
- **Integrated Management Dashboards**:
  - **Aspire Dashboard**: Centralized logs, metrics, and distributed tracing at `http://localhost:18888`.
  - **RabbitMQ UI**: One-click access to the RabbitMQ management console.
  - **Redis Insight**: Integrated web-based UI to browse and manage cache keys.
- **Automatic Migrations**: The Identity service is configured to automatically apply EF Core migrations on startup when running via Aspire.

## 🚀 Getting Started

### Prerequisites
- [.NET 9.0+](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (ensure it is running)

### Running the System
1. Open the solution in your IDE (Visual Studio, Rider, or VS Code).
2. Set **`Pharma.AppHost`** as the startup project.
3. Press **F5** or run `dotnet run` from the `Pharma.AppHost` directory.
4. Access the Aspire Dashboard at [http://localhost:18888](http://localhost:18888) to monitor your services.

## 🛠️ Configuration Details

| Resource | Default Target Port | Management UI |
| :--- | :--- | :--- |
| **Postgres** | 5432 | External (DBeaver/pgAdmin) |
| **Redis** | 6379 | Redis Insight (via Dashboard) |
| **RabbitMQ** | 5672 | Management Plugin (via Dashboard) |

> [!NOTE]
> Ports are assigned dynamically by Aspire to avoid conflicts with other local services. Check the Aspire Dashboard for the current bindings if you need to connect external tools.

## 📁 Project Structure

```text
pharma-orchestration/
├── Pharma.AppHost/           # Orchestration logic
├── Pharma.ServiceDefaults/    # Shared service settings
└── Pharma.Orchestration.slnx  # Optimized solution format
```
