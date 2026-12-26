# Suna API

The C# API of Suna. It replaces `fradelli/nestjs-suna-api`, as the [decision record](https://github.com/fradelli/playbook/blob/main/docs/decisions/suna-csharp-api.md) explains.

## Business rules

The approved rules live in the playbook:

- [Live index](https://github.com/fradelli/playbook/blob/main/projects/suna/business-rules/README.md): the rules as they are now.
- [Pinned revision](https://github.com/fradelli/playbook/blob/1cf5a24a94a46b0c122404021104756ee8b8361e/projects/suna/business-rules/README.md): the revision that this API follows. Open roadmap tasks own the rules that it does not implement yet.

Rule IDs look like `SU-BR-001`. [`CLAUDE.md`](CLAUDE.md#business-rules) says how to cite them. Update the pin when the API matches a newer merged revision.

## Requirements

- .NET SDK 10, at the version of [`global.json`](global.json)
- Docker, for the local PostgreSQL, the local inbox, and the integration tests
- Node.js 24, only for the governance check

## Run

```shell
docker compose up --detach --wait
dotnet run --project src/Suna.Api -- migrate
dotnet run --project src/Suna.Api
```

The API answers at `http://localhost:3000`, the port that the frontend expects. In development, the contract is at `http://localhost:3000/openapi/suna-api.json`.

The local PostgreSQL uses port 5433 of `127.0.0.1`. Do not write `localhost` in the connection string: on Windows it tries IPv6 first and takes about two seconds to connect. `migrate` creates or updates its tables; run it again after a pull that brings a migration.

Only an invited email can sign in. Invite one with `dotnet run --project src/Suna.Api -- beta-testers invite`. The emails arrive in the local inbox, at `http://localhost:8026`, and never leave the machine. To sign in with Google, set `Auth__GoogleClientId` to the client ID that the web app uses.

## Validate

```shell
dotnet restore Suna.slnx --locked-mode
dotnet format Suna.slnx --no-restore --verify-no-changes
dotnet build Suna.slnx --no-restore
dotnet test --solution Suna.slnx --no-build
```

After a change to an endpoint, regenerate the contract and commit it. The path is relative to `src/Suna.Api`.

```shell
dotnet run --project src/Suna.Api --no-launch-profile -- generate-openapi ../../openapi/suna-api.json
```

After a change to a package, run `dotnet restore Suna.slnx` and commit the `packages.lock.json` files.

## Configuration

The API reads environment variables and stops at startup when one is wrong. The message names the variable and not its value.

| Variable | Required | Meaning |
| --- | --- | --- |
| `Database__ConnectionString` | Yes | PostgreSQL connection string |
| `Auth__Secret` | Yes | Random text of at least 32 characters, different in each environment |
| `Auth__WebAppUrl` | Yes | Origin of the web app, which opens the magic links |
| `Auth__GoogleClientId` | Outside development | ID of the web app in Google, which is public. Without it, in development, Google sign-in answers 503 |
| `Auth__CrossSiteCookie` | No | `true` when the web app and the API have different sites, as in preview |
| `Email__Host` and `Email__FromAddress` | Yes | SMTP server and sender. Outside development the server must use TLS |
| `Email__Port` | No | 587 by default |
| `Email__User` and `Email__Password` | No | SMTP credentials |
| `Cors__AllowedOrigins__0`, `__1`, … | Yes | Exact browser origins. Outside development they use `https` and a public host, and must accept `Auth__WebAppUrl` |
| `Cors__VercelPreview__ProjectSlug` and `Cors__VercelPreview__TeamSlug` | No | Accept the previews of one Vercel project. Not allowed in production |
| `Proxy__TrustForwardedHeaders` | No | `true` only behind one proxy, so the rate limit sees the address of the client |

`ASPNETCORE_ENVIRONMENT` is `Development`, `Staging` for preview, or `Production`, which is the default.

## Documents

- [Architecture](docs/architecture.md): modules, results, errors, and the HTTP foundation
- [Authentication](docs/authentication.md): sign-in, sessions, errors, and Beta testers
- [Player profile](docs/players.md): operations, behavior, and errors
- [Persistence](docs/persistence.md): database conventions and migrations
- [Agent rules](CLAUDE.md)
- [Changelog](CHANGELOG.md)
