# Bakšiš

A mobile app for giving and receiving tips by QR code, without cash. A guest scans a code, picks an amount and pays. The first market is Austria, in EUR.

**Status:** v0.5 in progress. You can register, sign in, manage your account, show your personal QR code, turn on receiving tips with Stripe and scan the QR code of another person, in English or German. Payments come later.

## Stack

| Part | Technology |
| --- | --- |
| Backend | ASP.NET Core (.NET 10), EF Core |
| Accounts | ASP.NET Core Identity, JWT access tokens, rotating refresh tokens |
| Email | MailKit, with Mailpit as the local inbox |
| Data | PostgreSQL 18, Redis 8 |
| Mobile | React Native (Expo SDK 58), Expo Router, TanStack Query, TypeScript |
| Tests | xUnit, Testcontainers, Jest |
| CI | GitHub Actions |
| Web (planned) | React, TypeScript |
| Payments | Stripe Connect. Turning on receiving works, payments are planned |

## Backend structure

Dependencies point inwards, so business rules don't know about the database or HTTP.

| Project | Contains | Depends on |
| --- | --- | --- |
| `Baksis.Domain` | Entities and business rules | nothing |
| `Baksis.Application` | Use cases and interfaces | Domain |
| `Baksis.Infrastructure` | EF Core, PostgreSQL, Redis, Identity, email, Stripe | Application |
| `Baksis.Api` | HTTP endpoints, JWT and startup | Infrastructure |

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```shell
docker compose -f deploy/docker-compose.yml up -d --wait
cd backend
dotnet user-secrets set "Jwt:SigningKey" "<any random text of at least 32 characters>" --project src/Baksis.Api
dotnet tool restore
dotnet build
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

### Connect Stripe

Everything except receiving tips works without this. You need a [Stripe account](https://dashboard.stripe.com/register) with Connect turned on. Use the test keys, so no real money moves.

```shell
dotnet user-secrets set "Stripe:SecretKey" "<sk_test_...>" --project src/Baksis.Api
```

Each user gets their own Stripe account. Stripe collects the identity and bank details on its own page and takes its fees from that account, so neither passes through this API.

Stripe reports later changes to `/api/v1/webhooks/stripe-accounts`. Create an event destination for connected accounts with the event `v2.core.account[configuration.merchant].capability_status_updated`, and set its secret as `Stripe:WebhookSecret`. You don't need it on your computer, because the API also asks Stripe when the app checks a pending account.

## Run the mobile app

You need [Node.js 24](https://nodejs.org) and the running backend from the previous section.

```shell
cd mobile
npm install
npm start
```

Then choose where to open the app:

- **In the browser:** press `w`. This is the fastest preview, but a page reload signs you out, because a browser has no secure storage.
- **On your phone:** install [Expo Go](https://expo.dev/go) and scan the QR code from the terminal. The phone and the computer must be on the same Wi-Fi. Start the API with `dotnet run --project src/Baksis.Api --launch-profile lan`, so that the phone can reach it, and allow it if Windows Firewall asks.

The app finds the API on the computer that serves it. To use another address, set `EXPO_PUBLIC_API_URL`, for example in `mobile/.env.local`.

| Folder in `mobile/src` | Contains |
| --- | --- |
| `app` | Screens. The file name is the address, so `sign-in.tsx` is `/sign-in` |
| `api` | Calls to the API and its errors |
| `session` | Tokens: secure storage, automatic refresh, sign-out |
| `i18n` | Texts in English and German, and the choice of language |
| `components` | Shared buttons, fields and texts |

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
| PATCH | `/api/v1/users/me` | signed-in user | Changes your display name |
| POST | `/api/v1/users/me/delete` | signed-in user | Deletes your account for good. Needs the password |
| GET | `/api/v1/users/me/qr` | signed-in user | Returns the link for your personal QR. It never changes |
| GET | `/api/v1/tip-codes/{code}` | anyone with a QR | Returns the name behind a QR and whether that person can receive tips |
| GET | `/api/v1/receiver` | signed-in user | Tells whether you can receive tips: `NotStarted`, `Pending` or `Active` |
| POST | `/api/v1/receiver/onboarding` | signed-in user | Returns the address of Stripe's form for identity and bank details |
| POST | `/api/v1/webhooks/stripe-accounts` | Stripe, checked by signature | Reports that Stripe allowed or stopped an account |
| GET | `/api/v1/admin/users` | admin | Lists accounts, with `page` and `pageSize` |

The personal QR holds a link such as `baksis://t/k7Qm2xPa`, which only the app opens. The setting `TipLinks:BaseUrl` changes its start. Set it to an `https` address only on a domain that the project owns, because a phone camera opens that address too.

Error messages and emails are in German when the request has the header `Accept-Language: de`, and in English otherwise. The translations are in `backend/src/Baksis.Application/Texts.de.resx`.

If a refresh token is used twice, its whole session ends, because a stolen copy may be in use.

The API cannot make the first admin. Register an account, then run this from the `backend` folder:

```shell
dotnet run --no-build --project src/Baksis.Api -- make-admin ana@example.com
```

The new role applies at the next sign-in or refresh.

## Run the tests

### Backend

Docker must be running, because the integration tests start their own PostgreSQL, Redis and Mailpit. Stripe is replaced by a small fake server, so they need no Stripe account.

```shell
cd backend
dotnet test
```

To run only one class while you work on it:

```shell
dotnet test --project tests/Baksis.IntegrationTests --filter-class "*ResetPasswordTests"
```

### Mobile

These need neither Docker nor a phone.

```shell
cd mobile
npm run lint
npm run typecheck
npm test
```

`npx jest --watch` runs the affected tests again on every save.
