# Pharma Shared Kernel

This repository contains shared components used across the Pharma microservices ecosystem. It is published as a set of NuGet packages to GitHub Packages.

## Projects

- **Pharma.SharedKernel.Domain**: Core domain abstractions and base classes like `AuditableEntity`.
- **Pharma.SharedKernel.Application**: Shared application layer logic, including `OperationResult`, generic repository interfaces, MediatR behaviors, and pagination models.
- **Pharma.SharedKernel.Infrastructure**: Implementation of generic repositories and Unit of Work based on Entity Framework Core.

## Usage

### Prerequisites

To consume these packages, you must have a GitHub Personal Access Token (PAT) with `read:packages` scope.

### Configuration

Add a `nuget.config` to your project root to authenticate with GitHub Packages:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="github" value="https://nuget.pkg.github.com/longtrinh280/index.json" />
  </packageSources>
</configuration>
```

### Installation

```bash
dotnet add package Pharma.SharedKernel.Domain
dotnet add package Pharma.SharedKernel.Application
dotnet add package Pharma.SharedKernel.Infrastructure
```

## Publishing New Versions

1. Update the version in the `.csproj` files.
2. Build and Pack: `dotnet pack -c Release`
3. Push to GitHub: `dotnet nuget push "**/*.nupkg" --source "github" --api-key YOUR_PAT`
