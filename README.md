# Suna API

The C# API of Suna. It replaces `fradelli/nestjs-suna-api`, as the [decision record](https://github.com/fradelli/playbook/blob/main/docs/decisions/suna-csharp-api.md) explains.

The approved product behavior is in the [Suna business rules](https://github.com/fradelli/playbook/blob/main/projects/suna/business-rules/README.md).

## Requirements

- .NET SDK 10, at the version of [`global.json`](global.json)
- Docker, for the local PostgreSQL and the integration tests
- Node.js 24, only for the governance check

## Run

```shell
docker compose up --detach --wait
dotnet run --project src/Suna.Api
```

The API answers at `http://localhost:3000`, the port that the frontend expects. In development, the contract is at `http://localhost:3000/openapi/suna-api.json`.

The local PostgreSQL uses port 5433.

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
| `Cors__AllowedOrigins__0`, `__1`, … | Yes | Exact browser origins. Outside development they use `https` and a public host |
| `Cors__VercelPreview__ProjectSlug` and `Cors__VercelPreview__TeamSlug` | No | Accept the previews of one Vercel project. Not allowed in production |
| `Proxy__TrustForwardedHeaders` | No | `true` only behind one proxy, so the rate limit sees the address of the client |

`ASPNETCORE_ENVIRONMENT` is `Development`, `Staging` for preview, or `Production`, which is the default.

## Documents

- [Architecture](docs/architecture.md): modules, results, errors, and the HTTP foundation
- [Agent rules](CLAUDE.md)
- [Changelog](CHANGELOG.md)
