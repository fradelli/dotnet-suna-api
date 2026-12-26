# Suna API rules

Rules for working in `fradelli/dotnet-suna-api`, the C# API of Suna. Shared rules live in the playbook; this file holds what is specific to this repository.

## Playbook

The roadmap and the shared standards live in [`fradelli/playbook`](https://github.com/fradelli/playbook), cloned locally at `../../pb/playbook`. Tasks of this repository use the `SU-` prefix.

- Before implementing, read the playbook [`CLAUDE.md`](https://github.com/fradelli/playbook/blob/main/CLAUDE.md), then [`projects/suna/ACTIVE.md`](https://github.com/fradelli/playbook/blob/main/projects/suna/ACTIVE.md), then only the selected task and its Inputs.
- Follow the standards the task cites, and always the [writing](https://github.com/fradelli/playbook/blob/main/standards/general/writing.md) and [pull request](https://github.com/fradelli/playbook/blob/main/standards/general/pull-requests.md) standards.
- Change roadmap tasks, status, and `ACTIVE.md` only in the playbook, following its [integration standard](https://github.com/fradelli/playbook/blob/main/standards/general/playbook-integration.md).
- Put a new rule where the integration standard's placement table says.

## Code

- Read [`docs/architecture.md`](docs/architecture.md) before adding a module, an error, or an endpoint, and [`docs/persistence.md`](docs/persistence.md) before changing a table, and [`docs/authentication.md`](docs/authentication.md) before protecting an endpoint or storing personal data.
- Treat `fradelli/nestjs-suna-api` as a reference for behavior. The business rules win over it.
- Keep package versions in `Directory.Packages.props`, on the 10.x line for Microsoft and Npgsql packages.
- Never edit `openapi/suna-api.json` by hand; regenerate it with the command in [`README.md`](README.md#validate).
- Never apply a migration at startup.

## Business rules

- Read the rules through the links in [`README.md`](README.md#business-rules).
- Cite each `SU-BR-` ID that a new or changed test enforces in a comment right above the test, such as `// SU-BR-007` or `// SU-BR-016 and SU-BR-018`.
- Cite the affected IDs in the description of a pull request that enforces or changes a rule.

## Git and validation

- Start from `develop`. Name the branch `claude/<task ID>-<description>` or `codex/<task ID>-<description>`.
- Run the commands of [`README.md`](README.md#validate) before a commit.
- Add the entry to `CHANGELOG.md` in the task pull request.
- Never commit credentials, tokens, personal data, or local environment files. This repository is public.
