# ✅ Clean Architecture — Quick Practical Checklist

### 1. Domain Layer
- [ ] The **Domain** must not reference EF Core, ASP.NET, or any external framework.
- [ ] Contains only **Entities**, **Value Objects**, **Domain Events**, **Business Rules**, and **Exceptions**.
- [ ] Core business logic (invariants) should live here — never leak into the Application layer.

---

### 2. Application Layer
- [ ] Contains **all Use Cases** (Command/Handler/Validator).
- [ ] Must not access the database or external systems directly — only through **Interfaces**.
- [ ] If using MediatR, implement **Pipeline Behaviors** for Validation, Logging, and Transaction handling.
- [ ] No UI or framework dependencies — pure C# logic only.

---

### 3. Infrastructure Layer
- [ ] **Implements** interfaces defined in the Application layer (e.g., `IUserRepository`, `ITokenService`).
- [ ] Contains concrete implementations: EF Core, JWT, Redis, FileStorage, Email, etc.
- [ ] Must be **registered in the DI container** at startup (via a `DependencyInjection` class).

---

### 4. API Layer
- [ ] Controllers are thin — only handle **orchestration & light validation**, then call the Use Case (via MediatR or Service).
- [ ] No business logic inside Controllers.
- [ ] Never call the database or Infrastructure services directly.

---

### 5. Testing
- [ ] Each **Handler (Use Case)** should have independent Unit Tests.
- [ ] Write tests for both **positive** and **negative** paths (e.g., login failure, invalid input, duplicate data).
- [ ] Use **mocked repositories/services** instead of real database connections.

---

### ✅ Summary
> Clean Architecture ensures clear separation of concerns, high testability, scalability, and resilience to technology changes.

# 📂 Layer-by-Layer Breakdown

## 1. Pharma.Identity.Domain
> The core business layer — pure logic, no dependencies on frameworks.

**Folders**
```
Domain/
├── Entities/
│ ├── User.cs
│ ├── Role.cs
│ └── RefreshToken.cs
├── ValueObjects/
│ ├── Email.cs
│ └── PasswordHash.cs
├── Exceptions/
│ └── InvalidEmailException.cs
├── Events/
│ └── UserRegisteredEvent.cs
└── Interfaces/
└── IAggregateRoot.cs
```

---

## 2. Pharma.Identity.Application
> Contains all use cases (Commands / Queries) — each one is a vertical slice.

**Folders**
```
Application/
├── Common/
│ ├── Interfaces/
│ │ ├── IUserRepository.cs
│ │ ├── IJwtTokenService.cs
│ │ └── IEmailSender.cs
│ ├── Behaviors/
│ │ ├── ValidationBehavior.cs
│ │ ├── LoggingBehavior.cs
│ │ └── TransactionBehavior.cs
│ └── Exceptions/
│ └── NotFoundException.cs
│
├── Users/
│ ├── Commands/
│ │ ├── RegisterUser/
│ │ │ ├── RegisterUserCommand.cs
│ │ │ ├── RegisterUserHandler.cs
│ │ │ └── RegisterUserValidator.cs
│ │ └── LoginUser/
│ │ ├── LoginUserCommand.cs
│ │ ├── LoginUserHandler.cs
│ │ └── LoginUserValidator.cs
│ └── Queries/
│ └── GetUserById/
│ ├── GetUserByIdQuery.cs
│ ├── GetUserByIdHandler.cs
│ └── GetUserByIdValidator.cs
```

> Each use case is an independent vertical slice — easy to test and maintain.

---

## 3. Pharma.Identity.Infrastructure
> Contains concrete implementations and integrations with external systems.

**Folders**

```
Infrastructure/
├── Persistence/
│ ├── IdentityDbContext.cs
│ ├── Configurations/
│ │ ├── UserConfiguration.cs
│ │ └── RoleConfiguration.cs
│ └── Migrations/
│
├── Authentication/
│ ├── JwtTokenService.cs
│ └── PasswordHasher.cs
│
├── Email/
│ └── SmtpEmailSender.cs
│
├── Repositories/
│ └── UserRepository.cs
│
└── DependencyInjection/
└── InfrastructureServiceRegistration.cs
```

## 4. Pharma.Identity.API
> Entry point — presentation layer (controllers, middleware, startup configuration).

**Folders**

```
API/
├── Controllers/
│ ├── AuthController.cs
│ └── UsersController.cs
│
├── Middlewares/
│ ├── ExceptionHandlingMiddleware.cs
│ └── LoggingMiddleware.cs
│
├── Configurations/
│ ├── SwaggerConfiguration.cs
│ ├── AuthenticationConfiguration.cs
│ └── ApplicationBuilderExtensions.cs
│
└── Program.cs
```