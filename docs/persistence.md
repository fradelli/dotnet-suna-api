# Persistence

How the API stores data. For anyone who adds or changes a table.

The database is PostgreSQL 18, in Compose, in the tests, and in the deployed environments. The API reads and writes it with EF Core 10 and one `DbContext`, `SunaDbContext`.

## Conventions

| Topic | Rule |
| --- | --- |
| Names | Tables in the plural, and everything in `snake_case`. A naming convention does it, so write no table or column name by hand |
| IDs | `uuid`, version 7, created by the application with `Guid.CreateVersion7()`. A fixed catalog uses its public code as the key, such as `sports.code` |
| Timestamps | `timestamp with time zone`, in UTC, with a name that ends in `_at` |
| Fixed values | `text` with the public code, such as `beach_tennis`. Never the number of a C# enum |
| Fixed catalogs | Seeded by the migration, with `HasData` in the entity configuration |
| Mapping | One `IEntityTypeConfiguration` for each entity, in the folder of its module |

The domain types carry no EF Core attribute.

## Transactions

Two requests can change the same row at the same time. A use case that reads a row and then decides locks it first, inside a transaction. A read that comes before the lock uses `AsNoTracking`, because EF Core returns the copy that it already tracks. `ISessionStore.LockSessionAsync` is an example, and `RowLock` in the integration tests proves that the lock works.

## Create a migration

```shell
dotnet tool restore
dotnet ef migrations add <Name> --project src/Suna.Infrastructure --startup-project src/Suna.Api --output-dir Persistence/Migrations
```

Read the generated file before the commit. Never edit a migration that is already in `develop`; add another one. A test fails when the model has a change without a migration.

## Apply the migrations

This command takes an empty or older database to the current schema, and it can run again:

```shell
dotnet run --project src/Suna.Api -- migrate
```

The container image has the same command: `docker run <image> migrate`. A deploy step runs it before the new version starts. Starting the API applies no migration, so two instances never migrate at the same time.

## Logs

The API logs the type of a database error and never its message, because the message can hold the value of a column. `AddInfrastructure` turns off the EF Core events that would log it.
