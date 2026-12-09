# Local Development

This guide explains how to configure, initialize, build, and run OrderManagement directly from the Windows host without Docker Compose.

For the containerized setup, see the [Docker Compose local-development guide](docker-compose.md).

## Prerequisites

Local development requires:

- .NET 10 SDK
- SQL Server
- EF Core command-line tools (`dotnet-ef`)
- Git
- PowerShell

Run commands from the solution root unless a different directory is explicitly specified.

## Local Secret Configuration

The API requires:

- A SQL Server connection string
- JWT issuer and audience values
- A JWT signing key
- A token-expiration value

Sensitive settings are stored with .NET User Secrets rather than committed to source control.

Move to the API project directory:

```powershell
cd .\src\OrderManagement.Api
```

Configure the connection string:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your SQL Server connection string>"
```

Configure JWT settings:

```powershell
dotnet user-secrets set "Jwt:Issuer" "OrderManagement.Api"
dotnet user-secrets set "Jwt:Audience" "OrderManagement.Client"
dotnet user-secrets set "Jwt:SigningKey" "<your development signing key>"
dotnet user-secrets set "Jwt:ExpirationMinutes" "60"
```

The JWT signing key must contain at least 32 characters.

Do not commit real connection strings, passwords, JWT signing keys, or generated secret files to the repository.

Return to the solution root before running the remaining commands:

```powershell
cd ..\..
```

## Database Setup

OrderManagement uses SQL Server through Entity Framework Core.

The database schema includes:

- Products
- Customers
- Orders
- Order items
- Customer-to-order relationships
- Order-to-order-item relationships
- EF Core migration history

Ensure that the SQL Server instance referenced by `DefaultConnection` is running and accessible.

Apply the existing migrations from the solution root:

```powershell
dotnet ef database update `
  --project .\src\OrderManagement.Infrastructure `
  --startup-project .\src\OrderManagement.Api
```

This command:

- Builds the Infrastructure and API projects
- Reads the existing EF Core migrations
- Uses the API project for design-time configuration
- Connects through `ConnectionStrings:DefaultConnection`
- Applies migrations that have not yet been recorded in `__EFMigrationsHistory`

The command updates the schema. It does not create a new migration.

## Restore Dependencies

From the solution root, run:

```powershell
dotnet restore
```

This restores the NuGet dependencies required by the solution.

## Build the Solution

Run:

```powershell
dotnet build
```

Resolve build failures before starting the API or committing a checkpoint.

## Run the API

Start the API from the solution root:

```powershell
dotnet run --project .\src\OrderManagement.Api
```

The startup output reports the local HTTP and HTTPS addresses.

Use the reported address as the base URL for direct local development.

The API exposes OpenAPI metadata in the Development environment. Interactive Swagger UI support is planned separately and is not currently part of the verified setup.

## Verify the Application

Verify liveness using the address reported at startup:

```text
GET <local-base-url>/health/live
```

Verify readiness and SQL Server access:

```text
GET <local-base-url>/health/ready
```

Verify a database-backed request:

```text
GET <local-base-url>/api/products?pageNumber=1&pageSize=10
```

For the complete endpoint list and request examples, see the [API reference](api-reference.md).

## Run the Automated Tests

From the solution root, run:

```powershell
dotnet test
```

The automated integration tests use the `Testing` environment and SQLite in-memory persistence. Running the test suite does not require the development SQL Server database.

For coverage details and testing boundaries, see the [testing guide](testing.md).

## Standard Checkpoint Verification

Before a checkpoint commit, run:

```powershell
dotnet restore
dotnet build
dotnet test
git status
```

Do not commit when:

- The build fails
- A required test fails
- A secret appears in the  migration contains an unexpected destructive operation
- The application requires an undocumented manual fix

## Troubleshooting

### User Secrets are not being read

Confirm that:

- The API is running in the Development environment.
- The commands were executed from `src/OrderManagement.Api`.
- The configured secret names match the application configuration keys.
- The API project contains the expected User Secrets identifier.

List configured keys without sharing their values publicly:

```powershell
dotnet user-secrets list --project .\src\OrderManagement.Api
```

### Database connection fails

Confirm that:

- SQL Server is running.
- `ConnectionStrings:DefaultConnection` points to the correct server and port.
- The target database exists or can be created by the migration command.
- The configured login has access to the database.
- Encryption and certificate settings match the local SQL Server setup.

### Migrations fail

Confirm that:

- `dotnet-ef` is installed.
- The EF Core tool and project packages use compatible major versions.
- The Infrastructure project is passed through `--project`.
- The API project is passed through `--startup-project`.
- The connection string is available to the startup project.
- No migration contains an unexpected destructive change.

List the existing migrations:

```powershell
dotnet ef migrations list `
  --project .\src\OrderManagement.Infrastructure `
  --startup-project .\src\OrderManagement.Api
```

### The API starts but readiness is unhealthy

Verify:

- SQL Server is running.
- The connection string points to the expected database.
- The migrations have been applied.
- The database login can establish a connection.
- `/health/live` succeeds independently of `/health/ready`.

A successful liveness response with a failed readiness response means that the API process is running but a required dependency is unavailable.

### Protected endpoints return 401

A `401 Unauthorized` response means authentication is missing or invalid.

Confirm that the request includes:

```http
Authorization: Bearer <token>
```

### Protected endpoints return 403

A `403 Forbidden` response means the token was accepted, but the authenticated caller does not have the required role.

Product writes, customer endpoints, and order endpoints currently require the `Admin` role.

## Local Development Boundaries

The direct host workflow intentionally uses:

- .NET User Secrets for sensitive local configuration
- A locally accessible SQL Server instance
- Host-installed .NET and EF Core tools
- Manual migration application
- Development-only token generation

The direct host workflow is separate from the Docker Compose workflow. Avoid mixing host and container connection addresses:

- Host applications connect through the host SQL Server address.
- The Compose API connects to `database,1433`.
- Host tools connect to the Compose database through `localhost,1434`.