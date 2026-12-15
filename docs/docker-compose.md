# Docker Compose Local Development

This guide explains how to configure local secrets, start the API and database services, initialize and migrate the database, verify the containerized workflow, test data persistence, and troubleshoot the Docker Compose development environment.

## Architecture

The local Docker Compose environment contains three services:

- `api` builds and runs the ASP.NET Core API at `http://localhost:5050`.
- `database` runs the Azure SQL Database development container at `localhost,1434`.
- The API connects to SQL through the Compose service name `database` on container port `1433`.
- The `database-data` named volume preserves SQL data when the containers are removed and recreated.
- `redis` provides distributed caching on container port `6379`.
- The API connects to Redis through the Compose service name `redis`.
- Compose waits for the database and redis health check to pass before starting the API.

Connections use different addresses depending on where the client runs:

- Applications on the Windows host use `localhost,1434`.
- The API container uses `database,1433`.

## Prerequisites

The Docker Compose environment requires:

- Docker Desktop
- Docker Compose
- .NET 10 SDK
- EF Core command-line tools (`dotnet-ef`)
- PowerShell

Run all commands from the solution root unless stated otherwise.

## Secret Configuration

`compose.yaml` reads two environment variables from the host:

- `ORDERMANAGEMENT_DB_PASSWORD` supplies the database administrator password and the password embedded in the API connection string.
- `ORDERMANAGEMENT_JWT_SIGNING_KEY` supplies `Jwt__SigningKey` inside the API container.

Set both variables in the current PowerShell session:

```powershell
$env:ORDERMANAGEMENT_DB_PASSWORD = "<your strong local database password>"
$env:ORDERMANAGEMENT_JWT_SIGNING_KEY = "<your development signing key>"
```

These assignments are process-scoped. They remain available to commands launched from the current PowerShell session, but they must be loaded again in a new session.

Do not commit either secret, place the values directly in `compose.yaml`, or bake them into a container image.

Validate the Compose configuration without displaying the resolved secret values:

```powershell
docker compose config --quiet
```

Successful validation produces no output.

## Start the Stack

Build the API image and start the three-service environment:

```powershell
docker compose up --build
```

Compose performs the following work:

1. Builds the API image from the solution `Dockerfile`.
2. Creates the default Compose network.
3. Creates or reuses the `database-data` named volume.
4. Starts the database service.
5. Waits for the database health check to succeed.
6. Starts the API service.

The command runs in the foreground and displays logs from both services.

In another PowerShell window, inspect their status with:

```powershell
docker ps
```

The expected containers are:

```text
ordermanagement-api-1
ordermanagement-database-1
ordermanagement-redis-1
```

The database container should report a healthy status.

## Initialize the Database

A new named volume does not initially contain the `OrderManagement` database.

Load `ORDERMANAGEMENT_DB_PASSWORD` in the PowerShell session used for initialization, then create the database:

```powershell
docker exec ordermanagement-database-1 `
  /opt/mssql-tools18/bin/sqlcmd `
  -S localhost `
  -U sa `
  -P $env:ORDERMANAGEMENT_DB_PASSWORD `
  -C `
  -b `
  -Q "IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = N'OrderManagement') CREATE DATABASE [OrderManagement];"
```

The command is safe to run again because it creates the database only when it does not already exist.

Verify the database:

```powershell
docker exec ordermanagement-database-1 `
  /opt/mssql-tools18/bin/sqlcmd `
  -S localhost `
  -U sa `
  -P $env:ORDERMANAGEMENT_DB_PASSWORD `
  -C `
  -b `
  -d OrderManagement `
  -Q "SELECT DB_NAME() AS CurrentDatabase;"
```

The expected database name is:

```text
OrderManagement
```

## Apply EF Core Migrations

Apply the existing migrations from the Windows host to the Compose-managed database:

```powershell
dotnet ef database update `
  --project .\src\OrderManagement.Infrastructure `
  --startup-project .\src\OrderManagement.Api `
  --connection "Server=localhost,1434;Database=OrderManagement;User ID=sa;Password=$env:ORDERMANAGEMENT_DB_PASSWORD;Encrypt=True;TrustServerCertificate=True"
```

This local-development migration process uses:

- The source code on the Windows host
- The local .NET SDK
- The local `dotnet-ef` tool
- The database published by Docker on host port `1434`

The API does not automatically apply migrations during startup.

## Verify the Stack

Verify that the API process is running:

```text
GET http://localhost:5050/health/live
```

Verify that the API is ready and can reach the database:

```text
GET http://localhost:5050/health/ready
```

Verify a database-backed request:

```text
GET http://localhost:5050/api/products?pageNumber=1&pageSize=10
```

A new database should initially return an empty `items` collection with `200 OK`.

For a complete manual verification:

1. Create an Admin token.
2. Create and list a product.
3. Create a customer.
4. Place an order.
5. Retrieve the order and verify its item snapshot.
6. Verify that product stock was reduced.
7. Cancel the order.
8. Verify that the original product stock was restored.

## Redis Caching and Resilience

The API uses Redis to cache individual product responses.

### Cache-aside behavior

The `GetProductByIdHandler` implements the cache-aside pattern:

1. Attempt to retrieve the product response from Redis.
2. Return the cached response when available.
3. On a cache miss, retrieve the product from SQL Server.
4. Convert the domain product into `ProductResponse`.
5. Store the response in Redis.
6. Return the response to the caller.

Cached product responses expire after one minute.

### Cache invalidation

The application invalidates affected product cache entries after successful database persistence.

Invalidation occurs after:

- Product updates
- Product deletions
- Order placement that reduces inventory
- Order cancellation that restores inventory

For operations affecting multiple products, duplicate product IDs are eliminated before invalidation.

### Redis failure handling

Redis is a performance optimization, not the authoritative data source.

When Redis is unavailable:

- Product reads fall back to SQL Server.
- Cache failures are logged with the affected product ID.
- Cache-write failures do not prevent successful database responses.
- Caller-requested cancellation is preserved.

The Redis client uses the following development configuration:

| Setting | Value |
|---|---|
| Connection timeout | 1,000 ms |
| Asynchronous timeout | 1,000 ms |
| Synchronous timeout | 1,000 ms |
| Initial connection retries | 1 |
| Backlog policy | FailFast |

These settings were selected for the local development environment and should be reviewed before production deployment.

### Known limitations

Cache invalidation failures can temporarily leave outdated product responses in Redis until expiration.

Concurrent reads and writes can also introduce brief consistency windows.

The first request during a Redis outage may experience additional latency while connection initialization fails.

Product inventory changes use the authoritative database rather than cached product responses.

### Verified behavior

Manual testing confirmed:

- Redis cache population.
- Product-update cache invalidation.
- Cache repopulation with updated product data.
- Successful database fallback during Redis outages.
- Redis recovery after restarting the service.

During outage testing, repeated product requests averaged approximately 10 ms after the initial connection failure.

The first request with the final configuration took approximately 1.99 seconds.

These measurements describe the local development environment and are not production performance guarantees.

## Stop the Stack

When Compose is running in the foreground, press:

```text
Ctrl+C
```

To stop and remove the Compose containers and default network, run:

```powershell
docker compose down
```

This command retains the named database volume.

Start the stack again with:

```powershell
docker compose up --build
```

## Verify Named-Volume Persistence

After creating test data, stop and remove the Compose containers:

```powershell
docker compose down
```

Confirm that the named volume still exists:

```powershell
docker volume ls --filter "name=ordermanagement_database-data"
```

Recreate the containers:

```powershell
docker compose up --build
```

Query a database-backed endpoint again:

```text
GET http://localhost:5050/api/products?pageNumber=1&pageSize=10
```

Previously created products should still be returned. This verifies that data survives removal and recreation of the service containers.

Do not use the following command unless deletion of the local Compose database is intentional:

```powershell
docker compose down -v
```

The `-v` option removes the named volume and its database data.

## Troubleshooting

### Compose variables are not set

A warning such as:

```text
The "ORDERMANAGEMENT_DB_PASSWORD" variable is not set. Defaulting to a blank string.
```

means the command was executed from a PowerShell session where the required variable was not loaded.

Set both variables in that session before running a Compose command that may create or recreate containers:

```powershell
$env:ORDERMANAGEMENT_DB_PASSWORD = "<your strong local database password>"
$env:ORDERMANAGEMENT_JWT_SIGNING_KEY = "<your development signing key>"
```

Already-running containers retain the configuration supplied when they were created, but a new PowerShell session does not automatically inherit variables from another PowerShell session.

### Port is already allocated

The Compose stack publishes:

- API host port `5050`
- Database host port `1434`

If either port is unavailable, inspect running containers:

```powershell
docker ps
```

Stop older manually created containers or another process using the required port before starting Compose.

### Database container is not healthy

Inspect the service state:

```powershell
docker ps
```

Inspect the database logs:

```powershell
docker logs ordermanagement-database-1
```

Common causes include:

- A missing database password
- A password that does not meet complexity requirements
- Insufficient Docker resources
- Database initialization still in progress

### API readiness is unhealthy

Check:

```text
GET http://localhost:5050/health/ready
```

If readiness is unhealthy:

1. Confirm that the database container reports a healthy status.
2. Confirm that the `OrderManagement` database exists.
3. Confirm that the EF Core migrations were applied.
4. Confirm that the API connection string uses `database,1433`, not `localhost,1434`.
5. Inspect the combined Compose logs.

### Development authentication endpoint returns 404

The development token endpoint is available only when the API runs in the Development environment.

Confirm that `compose.yaml` supplies:

```yaml
ASPNETCORE_ENVIRONMENT: Development
```

The API startup logs should report:

```text
Hosting environment: Development
```

### Data Protection warnings

The API currently stores ASP.NET Core Data Protection keys inside its container filesystem and does not configure an XML encryptor.

These warnings do not prevent local API startup. Persistent and encrypted Data Protection key storage is not yet configured.

## Current Development Boundaries

The current Docker Compose workflow intentionally uses:

- Process-scoped PowerShell variables for local secrets
- Host-driven EF Core migration application
- Development-only authentication support
- A named volume for database persistence

Future deployment-hardening work will add:

- Repeatable Git-ignored local secret loading
- Development-only Swagger UI with JWT authorization
- A migration bundle or reviewed SQL deployment artifact
- Separation between deployment-time and runtime database permissions
- Persistent and protected Data Protection keys where required