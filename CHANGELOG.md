# Changelog

## [Unreleased]

### Added

- Link to the revision of the Suna business rules that the API follows, and the rule for citing `SU-BR-` IDs in tests (SU-E04-T06).
- `GET`, `POST`, and `PATCH /players/me`, with the player profile and what it still needs, and the profile in the `beta-testers` command (SU-E04-T05).
- Sign-in with Google for invited emails, linked to the account of the same email, and the `Auth__GoogleClientId` variable (SU-E04-T04).
- Sign-in with a magic link for invited emails, sessions with a refresh cookie, sign-out, emails by SMTP, and the `beta-testers` command (SU-E04-T03).
- `GET /sports`, with the sports and the player levels read from PostgreSQL, the first migration, and the `migrate` command (SU-E04-T02).
- Foundation of the C# API: configuration checked at startup, JSON logs, Problem Details, CORS, rate limit, health endpoints, and the OpenAPI contract (SU-E04-T01).

### Changed

- Validation errors come in `issues`, each with the `path` of the field in the JSON body, and no longer in `errors` (SU-E04-T10).
- The contract lists the error statuses and codes of each operation (SU-E04-T10).
- A request body has 100 KB at most (SU-E04-T10).
- Outside development, the API starts only when the CORS origins accept `Auth__WebAppUrl` (SU-E04-T10).

### Fixed

- A blocked or disabled account could not sign out (SU-E04-T10).
- Local readiness answered 503 on Windows, because `localhost` tried IPv6 first and the local PostgreSQL listens only on IPv4 (SU-E04-T02).

### Removed

- Sem alterações nesta categoria.
