# MyLargeApp 🚀

A production-grade **.NET Core** application built with **Clean Architecture**, integrating local AI inference via **Ollama (Phi-3)**, cloud AI via **Google Gemini** and **Anthropic Claude**, secure **OTP-based authentication** through SMTP, and a full **nCycle Auth** flow — deployed on **Monster** infrastructure.

---

## 📑 Table of Contents

- [Overview](#overview)
- [Tech Stack](#tech-stack)
- [Project Structure](#project-structure)
- [Architecture Layers](#architecture-layers)
- [AI Integrations](#ai-integrations)
- [Authentication & OTP](#authentication--otp)
- [Getting Started](#getting-started)
- [Environment Variables](#environment-variables)
- [Deployment on Monster](#deployment-on-monster)
- [Running Tests](#running-tests)
- [Contributing](#contributing)

---

## Overview

**MyLargeApp** is a modular, scalable enterprise API that follows [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) principles. It separates business rules from infrastructure concerns, enabling the system to remain testable, maintainable, and independent of external frameworks.

Key capabilities include:
- 🤖 Dual AI inference — local (Ollama/Phi-3) and cloud (Gemini, Claude)
- 🔐 OTP-based identity verification via SMTP
- 🔑 nCycle authentication lifecycle management
- 📦 CQRS pattern with MediatR
- 🗄️ Entity Framework Core with migrations
- 🧪 Layered unit, integration, and end-to-end test suites

---

## Tech Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 8 / ASP.NET Core |
| ORM | Entity Framework Core |
| CQRS / Mediator | MediatR |
| Validation | FluentValidation |
| Object Mapping | AutoMapper |
| Auth | ASP.NET Identity + nCycle Auth |
| OTP / Email | SMTP (MailKit / System.Net.Mail) |
| Local AI | Ollama — Phi-3 |
| Cloud AI | Google Gemini, Anthropic Claude |
| Message Broker | RabbitMQ / Kafka / Azure Service Bus |
| Containerisation | Docker + Docker Compose |
| Deployment Target | Monster Server |

---

## Project Structure

```
📁 MyLargeApp/
 ├── 📄 MyLargeApp.sln
 ├── 📄 .gitignore
 ├── 📄 README.md
 │
 ├── 📁 src/
 │    │
 │    ├── 📁 1. Domain/                     # Core business logic — zero external dependencies
 │    │    └── 📄 MyLargeApp.Domain.csproj
 │    │         ├── 📁 Entities/            # Enterprise objects (User, Order, etc.)
 │    │         ├── 📁 Exceptions/          # Domain-specific exceptions
 │    │         ├── 📁 ValueObjects/        # Immutable types (Address, Money, etc.)
 │    │         └── 📁 Interfaces/          # Repository & service contracts
 │    │
 │    ├── 📁 2. Application/                # Use-case orchestration — depends only on Domain
 │    │    └── 📄 MyLargeApp.Application.csproj
 │    │         ├── 📁 DTOs/                # Data Transfer Objects
 │    │         ├── 📁 UseCases/            # Commands, Queries & Handlers (CQRS)
 │    │         ├── 📁 Validators/          # FluentValidation rules
 │    │         ├── 📁 Mapping/             # AutoMapper profiles
 │    │         └── 📁 Interfaces/          # Contracts for external services (IEmailService, IAIService)
 │    │
 │    ├── 📁 3. Infrastructure/             # External integrations — depends on Application & Domain
 │    │    └── 📄 MyLargeApp.Infrastructure.csproj
 │    │         ├── 📁 Persistence/         # EF Core DbContext, Migrations, Seed data
 │    │         ├── 📁 Repositories/        # Concrete repository implementations
 │    │         ├── 📁 Identity/            # ASP.NET Identity, nCycle Auth, JWT
 │    │         ├── 📁 Services/            # OllamaService, GeminiService, ClaudeService, SmtpEmailService
 │    │         └── 📁 MessageBrokers/      # RabbitMQ / Kafka / Service Bus adapters
 │    │
 │    └── 📁 4. Presentation/              # API entry point — wires everything together via DI
 │         └── 📄 MyLargeApp.Api.csproj
 │              ├── 📁 Controllers/         # REST endpoints (versioned, attribute-routed)
 │              ├── 📁 Middleware/          # Global exception handler, request logging
 │              ├── 📁 Extensions/          # IServiceCollection extension methods for DI
 │              └── 📄 Program.cs           # App bootstrap and pipeline configuration
 │
 └── 📁 tests/
      ├── 📁 MyLargeApp.Domain.UnitTests/
      ├── 📁 MyLargeApp.Application.UnitTests/
      ├── 📁 MyLargeApp.Infrastructure.IntegrationTests/
      └── 📁 MyLargeApp.Api.EndToEndTests/
```

---

## Architecture Layers

### 1. Domain
The innermost ring. Contains pure business logic with **no NuGet dependencies** and no knowledge of databases, HTTP, or frameworks.

### 2. Application
Orchestrates use-cases by calling Domain interfaces. Houses CQRS handlers (`IRequestHandler<TCommand, TResult>`) and FluentValidation validators. Depends only on Domain.

### 3. Infrastructure
Implements every contract defined in Domain and Application: EF Core repositories, identity services, SMTP email delivery, AI service wrappers, and message-broker clients.

### 4. Presentation (API)
The composition root. Configures the DI container, middleware pipeline, and exposes REST controllers. It depends on both Application (for MediatR dispatch) and Infrastructure (for DI registration only).

---

## AI Integrations

### 🦙 Ollama — Phi-3 (Local)

Phi-3 runs **locally** on the Monster server via the Ollama runtime. This keeps sensitive data on-premise and eliminates round-trip latency to cloud providers.

**Setup Ollama on the server:**
```bash
# Install Ollama
curl -fsSL https://ollama.com/install.sh | sh

# Pull the Phi-3 model
ollama pull phi3

# Start the Ollama API (default: http://localhost:11434)
ollama serve
```

**Service registration (`Infrastructure/Services/OllamaService.cs`):**
```csharp
services.AddHttpClient<IOllamaService, OllamaService>(client =>
{
    client.BaseAddress = new Uri(configuration["Ollama:BaseUrl"]!);
});
```

**Sample request to Ollama:**
```json
POST http://localhost:11434/api/generate
{
  "model": "phi3",
  "prompt": "Your prompt here",
  "stream": false
}
```

---

### ✨ Google Gemini (Cloud)

Gemini is used for tasks that benefit from Google's foundation model capabilities (e.g., summarisation, document Q&A).

```csharp
services.AddHttpClient<IGeminiService, GeminiService>(client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
    client.DefaultRequestHeaders.Add("x-goog-api-key", configuration["Gemini:ApiKey"]);
});
```

---

### 🤖 Anthropic Claude (Cloud)

Claude is used for structured reasoning and long-context tasks.

```csharp
services.AddHttpClient<IClaudeService, ClaudeService>(client =>
{
    client.BaseAddress = new Uri("https://api.anthropic.com/");
    client.DefaultRequestHeaders.Add("x-api-key", configuration["Claude:ApiKey"]);
    client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
});
```

---

## Authentication & OTP

### nCycle Auth Flow

The application implements a full **nCycle authentication lifecycle**:

```
Register → Send OTP → Verify OTP → Issue JWT → Refresh Token → Revoke / Logout
```

| Step | Endpoint | Description |
|---|---|---|
| Register | `POST /api/auth/register` | Creates user, triggers OTP email |
| Verify OTP | `POST /api/auth/verify-otp` | Validates the 6-digit code |
| Login | `POST /api/auth/login` | Issues JWT + Refresh Token |
| Refresh | `POST /api/auth/refresh` | Rotates tokens silently |
| Logout | `POST /api/auth/logout` | Revokes refresh token |
| Resend OTP | `POST /api/auth/resend-otp` | Resends OTP via SMTP |

---

### SMTP OTP Email

OTPs are generated server-side, stored (hashed) with a **TTL of 10 minutes**, and delivered via SMTP.

**Service registration:**
```csharp
services.Configure<SmtpSettings>(configuration.GetSection("Smtp"));
services.AddTransient<IEmailService, SmtpEmailService>();
```

**`appsettings.json` — SMTP block:**
```json
"Smtp": {
  "Host": "smtp.your-provider.com",
  "Port": 587,
  "EnableSsl": true,
  "Username": "no-reply@mylargeapp.com",
  "Password": "<your-smtp-password>",
  "FromName": "MyLargeApp",
  "FromAddress": "no-reply@mylargeapp.com"
}
```

**OTP generation snippet:**
```csharp
var otp = Random.Shared.Next(100000, 999999).ToString();
var hashed = BCrypt.Net.BCrypt.HashPassword(otp);
await _otpRepository.StoreAsync(userId, hashed, expiry: TimeSpan.FromMinutes(10));
await _emailService.SendOtpAsync(user.Email, otp);
```

---

## Getting Started

### Prerequisites

| Tool | Version |
|---|---|
| .NET SDK | 8.0+ |
| Docker & Docker Compose | Latest |
| Ollama | Latest |
| SQL Server / PostgreSQL | Latest |

### Local Development

```bash
# 1. Clone the repository
git clone https://github.com/your-org/MyLargeApp.git
cd MyLargeApp

# 2. Restore dependencies
dotnet restore

# 3. Copy and configure environment settings
cp src/4.\ Presentation/appsettings.example.json \
   src/4.\ Presentation/appsettings.Development.json
# → Fill in ConnectionStrings, Smtp, Gemini, Claude, Ollama keys

# 4. Apply EF Core migrations
dotnet ef database update \
  --project src/3.\ Infrastructure \
  --startup-project src/4.\ Presentation

# 5. Start Ollama with Phi-3
ollama pull phi3 && ollama serve &

# 6. Run the API
dotnet run --project src/4.\ Presentation
```

The API will be available at `https://localhost:7001` and `http://localhost:5001`.

---

## Environment Variables

All secrets should be injected via environment variables or a secrets manager in production. **Never commit secrets to source control.**

```env
# Database
ConnectionStrings__Default=Server=...;Database=MyLargeAppDb;...

# JWT
Jwt__Secret=<256-bit-secret>
Jwt__Issuer=MyLargeApp
Jwt__Audience=MyLargeAppClient
Jwt__ExpiryMinutes=60

# SMTP
Smtp__Host=smtp.your-provider.com
Smtp__Port=587
Smtp__Username=no-reply@mylargeapp.com
Smtp__Password=<smtp-password>

# Ollama (local)
Ollama__BaseUrl=http://localhost:11434

# Gemini
Gemini__ApiKey=<gemini-api-key>

# Claude
Claude__ApiKey=<anthropic-api-key>
```

---

## Deployment on Monster

### 1. Build the Docker Image

```bash
docker build -t mylargeapp:latest \
  -f src/4.\ Presentation/Dockerfile .
```

### 2. Docker Compose (Full Stack)

```yaml
# docker-compose.yml
version: '3.9'

services:
  api:
    image: mylargeapp:latest
    ports:
      - "5001:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__Default=${DB_CONNECTION}
      - Jwt__Secret=${JWT_SECRET}
      - Smtp__Password=${SMTP_PASSWORD}
      - Gemini__ApiKey=${GEMINI_API_KEY}
      - Claude__ApiKey=${CLAUDE_API_KEY}
      - Ollama__BaseUrl=http://ollama:11434
    depends_on:
      - db
      - ollama

  db:
    image: postgres:16
    environment:
      POSTGRES_DB: MyLargeAppDb
      POSTGRES_USER: ${DB_USER}
      POSTGRES_PASSWORD: ${DB_PASSWORD}
    volumes:
      - db_data:/var/lib/postgresql/data

  ollama:
    image: ollama/ollama:latest
    volumes:
      - ollama_data:/root/.ollama
    ports:
      - "11434:11434"

volumes:
  db_data:
  ollama_data:
```

### 3. Deploy to Monster Server

```bash
# SSH into Monster
ssh deploy@<monster-server-ip>

# Pull latest code
cd /opt/mylargeapp
git pull origin main

# Pull the Phi-3 model (first-time or model update)
docker compose exec ollama ollama pull phi3

# Apply database migrations
docker compose run --rm api \
  dotnet ef database update \
  --project /app/Infrastructure \
  --startup-project /app/Api

# Rebuild and restart services (zero-downtime rolling restart)
docker compose pull
docker compose up -d --build --remove-orphans

# Verify all containers are healthy
docker compose ps
docker compose logs -f api
```

### 4. Health Check

```bash
curl https://<monster-domain>/health
# Expected: { "status": "Healthy" }
```

### 5. Reverse Proxy (Nginx)

```nginx
server {
    listen 443 ssl;
    server_name api.mylargeapp.com;

    ssl_certificate     /etc/letsencrypt/live/api.mylargeapp.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/api.mylargeapp.com/privkey.pem;

    location / {
        proxy_pass         http://localhost:5001;
        proxy_http_version 1.1;
        proxy_set_header   Upgrade $http_upgrade;
        proxy_set_header   Connection keep-alive;
        proxy_set_header   Host $host;
        proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header   X-Forwarded-Proto $scheme;
    }
}
```

---

## Running Tests

```bash
# All tests
dotnet test

# Domain unit tests only
dotnet test tests/MyLargeApp.Domain.UnitTests

# Application unit tests only
dotnet test tests/MyLargeApp.Application.UnitTests

# Infrastructure integration tests (requires running DB)
dotnet test tests/MyLargeApp.Infrastructure.IntegrationTests

# End-to-end tests (requires full stack running)
dotnet test tests/MyLargeApp.Api.EndToEndTests

# With coverage report
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:**/coverage.cobertura.xml -targetdir:coverage-report
```

---

## Contributing

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/your-feature`
3. Commit with a meaningful message: `git commit -m "feat: add X"`
4. Push and open a Pull Request against `main`
5. Ensure all tests pass and coverage does not drop

---

> Built with ❤️ using Clean Architecture, .NET 8, Ollama Phi-3, Google Gemini, Anthropic Claude, and nCycle Auth.