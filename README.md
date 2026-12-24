# Bakšiš

A mobile app for giving and receiving tips by QR code, without cash. A guest scans a code, picks an amount and pays. The first market is Austria, in EUR.

**Status:** v0.2 in progress. The backend has registration, sign-in and sessions. Roles, the mobile app and payments come next.

## Stack

| Part | Technology |
| --- | --- |
| Backend | ASP.NET Core (.NET 10), EF Core |
| Accounts | ASP.NET Core Identity, JWT access tokens, rotating refresh tokens |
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
| `Baksis.Infrastructure` | EF Core, PostgreSQL, Redis, Identity | Application |
| `Baksis.Api` | HTTP endpoints, JWT and startup | Infrastructure |

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```shell
docker compose -f deploy/docker-compose.yml up -d --wait
cd backend
dotnet user-secrets set "Jwt:SigningKey" "<any random text of at least 32 characters>" --project src/Baksis.Api
dotnet tool restore
dotnet ef database update --project src/Baksis.Infrastructure --startup-project src/Baksis.Api
dotnet run --project src/Baksis.Api
```

The signing key is a secret, so it stays on your computer and never goes into Git. You set it once. On a server, use the environment variable `Jwt__SigningKey`.

| Address | Shows |
| --- | --- |
| http://localhost:5117/scalar | API documentation |
| http://localhost:5117/health/live | Whether the process responds |
| http://localhost:5117/health/ready | Whether PostgreSQL and Redis respond too |

## Accounts API

| Method | Path | Who | What it does |
| --- | --- | --- | --- |
| POST | `/api/v1/auth/register` | anyone | Creates an account |
| POST | `/api/v1/auth/login` | anyone | Returns an access token (15 minutes) and a refresh token (30 days) |
| POST | `/api/v1/auth/refresh` | anyone with a refresh token | Returns a new pair. The old refresh token stops working |
| POST | `/api/v1/auth/logout` | signed-in user | Ends the session of the given refresh token |
| GET | `/api/v1/users/me` | signed-in user | Returns your profile |

If a refresh token is used twice, its whole session ends, because a stolen copy may be in use.

## Run the tests

Docker must be running, because the integration tests start their own PostgreSQL and Redis.

```shell
cd backend
dotnet test
```
