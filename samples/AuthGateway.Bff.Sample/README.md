# AuthGateway.Bff.Sample

This sample uses PostgreSQL for durable BFF session persistence. The database is consumer-owned; the sample does not use SQLite or a local file database.

## Start PostgreSQL

From this directory:

```powershell
docker compose up -d
```

The Compose file starts PostgreSQL 17 and persists its data in a named Docker volume. The development connection string is in `appsettings.Development.json`; override it with `ConnectionStrings__BffSessions` when needed.

## Run the sample

Configure the issuer settings and the required `AuthGateway:ClientSecret`, then run:

```powershell
dotnet run
```

In Development only, the sample uses `EnsureCreatedAsync` to create the BFF tables for this demonstration. Production consumers must provision and evolve the BFF schema through their own reviewed migrations; automatic schema creation/migration is not enabled outside Development.

## Stop PostgreSQL

```powershell
docker compose down
```

Add `-v` only when you intentionally want to delete the sample database volume.
