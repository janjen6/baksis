# Bakšiš

A mobile app for giving and receiving tips by QR code, without cash. A guest scans a code, picks an amount and pays. The first market is Austria, in EUR.

**Status:** v0.1, the backend foundation. Accounts, the mobile app and payments come in the next phases.

## Stack

| Part | Technology |
| --- | --- |
| Backend | ASP.NET Core (.NET 10), EF Core |
| Data | PostgreSQL 18, Redis 8 |
| Tests | xUnit, Testcontainers |
| CI | GitHub Actions |
| Mobile (planned) | React Native (Expo), TypeScript |
| Web (planned) | React, TypeScript |
| Payments (planned) | Stripe Connect |

## Backend structure

Dependencies point inwards, so business rules don't know about the database or HTTP.

| Project | Contains | Depends on |
| --- | --- | --- |
| `Baksis.Domain` | Entities and business rules | nothing |
| `Baksis.Application` | Use cases and interfaces | Domain |
| `Baksis.Infrastructure` | EF Core, PostgreSQL, Redis | Application |
| `Baksis.Api` | HTTP endpoints and startup | Infrastructure |

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```shell
docker compose -f deploy/docker-compose.yml up -d --wait
cd backend
dotnet tool restore
dotnet ef database update --project src/Baksis.Infrastructure --startup-project src/Baksis.Api
dotnet run --project src/Baksis.Api
```

| Address | Shows |
| --- | --- |
| http://localhost:5117/scalar | API documentation |
| http://localhost:5117/health/live | Whether the process responds |
| http://localhost:5117/health/ready | Whether PostgreSQL and Redis respond too |

## Run the tests

Docker must be running, because the integration tests start their own PostgreSQL and Redis.

```shell
cd backend
dotnet test
```
