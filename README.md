# Bakšiš

A mobile app for giving and receiving tips by QR code, without cash. A guest scans a code, picks an amount and pays. The first market is Austria, in EUR.

**Status:** v0.2, accounts. The backend has registration, email confirmation, sign-in, password reset and an admin role. The mobile app comes next, then payments.

## Stack

| Part | Technology |
| --- | --- |
| Backend | ASP.NET Core (.NET 10), EF Core |
| Accounts | ASP.NET Core Identity, JWT access tokens, rotating refresh tokens |
| Email | MailKit, with Mailpit as the local inbox |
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
| `Baksis.Infrastructure` | EF Core, PostgreSQL, Redis, Identity, email | Application |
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
| http://localhost:8025 | Every email that the API sent. Nothing leaves your computer |

## Accounts API

| Method | Path | Who | What it does |
| --- | --- | --- | --- |
| POST | `/api/v1/auth/register` | anyone | Creates an account and emails a code |
| POST | `/api/v1/auth/confirm-email` | anyone with a code | Confirms the email. Sign-in works only after this |
| POST | `/api/v1/auth/resend-confirmation` | anyone | Emails a new code, at most once a minute |
| POST | `/api/v1/auth/forgot-password` | anyone | Emails a code for a new password, at most once a minute |
| POST | `/api/v1/auth/reset-password` | anyone with a code | Sets a new password and ends all sessions |
| POST | `/api/v1/auth/login` | anyone | Returns an access token (15 minutes) and a refresh token (30 days) |
| POST | `/api/v1/auth/refresh` | anyone with a refresh token | Returns a new pair. The old refresh token stops working |
| POST | `/api/v1/auth/logout` | signed-in user | Ends the session of the given refresh token |
| GET | `/api/v1/users/me` | signed-in user | Returns your profile |
| GET | `/api/v1/admin/users` | admin | Lists accounts, with `page` and `pageSize` |

If a refresh token is used twice, its whole session ends, because a stolen copy may be in use.

The API cannot make the first admin. Register an account, then run this from the `backend` folder:

```shell
dotnet run --no-build --project src/Baksis.Api -- make-admin ana@example.com
```

The new role applies at the next sign-in or refresh.

## Run the tests

Docker must be running, because the integration tests start their own PostgreSQL, Redis and Mailpit.

```shell
cd backend
dotnet test
```

To run only one class while you work on it:

```shell
dotnet test --project tests/Baksis.IntegrationTests --filter-class "*ResetPasswordTests"
```
