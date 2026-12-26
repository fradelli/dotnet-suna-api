# Architecture

How the Suna API is organized. For anyone who adds a feature. The stack comes from the [decision record](https://github.com/fradelli/playbook/blob/main/docs/decisions/suna-csharp-api.md).

## Projects

The API is a modular monolith. A dependency points only to a project lower in this table.

| Project | Holds | Must not reference |
| --- | --- | --- |
| `Suna.Api` | Controllers, request and response types, HTTP errors, OpenAPI, and composition | — |
| `Suna.Infrastructure` | Implementations of the ports: database, email, and external services | `Suna.Api` |
| `Suna.Application` | Use cases, their results, and the ports they need | ASP.NET Core, EF Core, Npgsql, OpenAPI |
| `Suna.Domain` | Entities and rules that need no input or output | Any other project, or those packages |

`ArchitectureTests` checks the references.

## Modules

Inside each project, one folder holds one module, such as `Sports`, `Auth`, or `Players`. A module calls another through a use case, never through its tables or internal types. Code that every module needs stays in the folders that exist now: `Errors`, `Results`, `Health`, and `Http`.

A controller calls the use case directly. A read that has no rule can use its port without a use case, as `SportsController` does. The API has no mediator, generic repository, or automatic mapping.

## Results and errors

- A use case returns `Result<T>`: the value, or an `ApplicationError` for a failure that it expects.
- `ApplicationError` has a kind, which decides the HTTP status, and a public code.
- A controller turns the error into a response with `this.ToProblem(error)`.
- An exception means a defect or an outage. It answers 500 with `internal_error` and never shows its message.

| Kind | Status |
| --- | --- |
| `Invalid` | 400 |
| `Unauthorized` | 401 |
| `Forbidden` | 403 |
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Gone` | 410 |
| `RuleViolation` | 422 |
| `Unavailable` | 503 |

Every error body is Problem Details (`application/problem+json`) with two more fields:

- `code`: stable, in `snake_case`. A client branches on it and never on the texts. `ErrorCodes` has the shared codes, which keep the names of the NestJS API; `service_unavailable` is new.
- `requestId`: the same value as the `X-Request-Id` header.

A fixed value, such as a sport, is accepted only as its exact public code. Another case or a list of codes fails validation.

A request that fails validation has the code `validation_error` and a list of `issues`. Each issue has a `message` for developers and a `path`, the JSON names that lead to the field:

```json
{ "path": ["displayName"], "message": "The displayName field is required." }
```

The path is empty when the issue is about the whole body. A value that the JSON reader cannot convert, such as an unknown sport, stops the reading, so it is the only issue.

In a request type, write a required number, date, or fixed value as nullable with `[Required]`. Without the `?`, the API cannot name the missing field. The contract still refuses `null`.

## HTTP foundation

- **Request ID:** the API keeps the `X-Request-Id` or `X-Correlation-Id` of the caller when it has only letters, digits, `.`, `_`, and `-`, up to 128 characters. Otherwise it creates one.
- **Logs:** one JSON object per line. The request line has method, path, status, and duration. Logs never hold the query, headers, body, IP address, or the message of an unexpected exception, because each can carry personal data. Do not put personal data in a path.
- **Rate limit:** 120 requests per minute for each client address, in the memory of one instance. An operation with another limit declares its own policy, as the sign-in ones do.
- **Body size:** 100 KB at most. A larger body answers 413.
- **CORS:** credentials are allowed, so the origins are exact. Outside development, the API does not start when they leave out `Auth__WebAppUrl`. A Vercel preview matches `https://<project>-<anything>-<team>.vercel.app`.
- **Health:** `/health/live` says that the process runs. `/health/ready` also needs the database, and waits for it for two seconds. Neither has a rate limit.

## Contract

`openapi/suna-api.json` is generated from the code and committed. CI fails when it is out of date. The frontend generates its client from it.

Each operation has an explicit name in `camelCase`, verb first, such as `getReadiness`. The generated client uses that name, so renaming it breaks the frontend.

Each operation lists its error statuses and the codes of each one:

- Name the errors of the use case with `[ProducesError(typeof(AuthErrors), nameof(AuthErrors.InvalidMagicLink))]` on the action.
- The API adds the errors of validation, session, rate limit, and defects by itself.
- The `default` response is for the errors of the HTTP layer, such as 413 and 415, and for codes that a client does not know yet.

The integration tests fail when an operation answers a code that its contract does not list.

## Authentication

An action that needs a session has `[Authorize]`. [Authentication](authentication.md) has the tokens, the cookie, and the sessions.
