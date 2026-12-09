# OrderManagement

OrderManagement is a .NET backend learning and portfolio project built around product, customer, inventory, and order-management workflows.

The current implementation demonstrates:

- ASP.NET Core controller-based APIs
- Layered Domain, Application, Infrastructure, and API projects
- Feature-oriented application organization
- Entity Framework Core with SQL Server
- Product CRUD operations
- Customer creation and retrieval
- Transactional order placement
- Inventory reduction and restoration
- Order retrieval, pagination, and cancellation
- Request validation and Problem Details
- Centralized exception handling
- Structured logging and health checks
- JWT authentication and role-based authorization
- Unit and HTTP integration testing
- SQLite in-memory persistence for integration tests
- A Dockerized API and database development environment
- Container-to-container networking through Docker Compose
- SQL database persistence through a named Docker volume
- Database health checks and dependency-aware API startup

## Project Structure

```text
OrderManagement
├── src
│   ├── OrderManagement.Api
│   ├── OrderManagement.Application
│   ├── OrderManagement.Domain
│   └── OrderManagement.Infrastructure
├── tests
│   ├── OrderManagement.UnitTests
│   └── OrderManagement.IntegrationTests
├── docs
│   ├── api-reference.md
│   ├── architecture.md
│   ├── docker-compose.md
│   ├── local-development.md
│   ├── security.md
│   └── testing.md
├── Dockerfile
├── compose.yaml
├── .dockerignore
└── OrderManagement.http
```

## Prerequisites

To build and run the project, you need:

- .NET 10 SDK
- Git
- Docker Desktop with Docker Compose

Direct non-containerized development also requires:

- SQL Server
- EF Core command-line tools (`dotnet-ef`)

## Quick Start with Docker Compose

The repository includes a two-service Docker Compose environment:

- `api` builds and runs the ASP.NET Core API at `http://localhost:5050`.
- `database` runs the Azure SQL Database development container at `localhost,1434`.
- The API connects to SQL through the Compose service name `database` on container port `1433`.
- The `database-data` named volume preserves SQL data when containers are removed and recreated.
- Compose waits for the database health check to pass before starting the API.

For secret configuration, startup, database initialization, EF Core migrations, verification, persistence testing, and troubleshooting, see the [Docker Compose guide](docs/docker-compose.md).

## Local Development

The API can also run directly from the Windows host using .NET User Secrets and a locally accessible SQL Server instance.

For configuration, database setup, migration, build, run, and troubleshooting instructions, see the [local-development guide](docs/local-development.md).

## Verify the Application

When running through Docker Compose, verify liveness:

```text
GET http://localhost:5050/health/live
```

Verify readiness and database connectivity:

```text
GET http://localhost:5050/health/ready
```

Verify a database-backed request:

```text
GET http://localhost:5050/api/products?pageNumber=1&pageSize=10
```

## Testing

Run the complete automated test suite from the solution root:

```powershell
dotnet test
```

The current verified suite contains **122 passing tests** across:

- Domain rules
- Application handlers
- EF Core persistence
- Transaction and rollback behavior
- HTTP endpoints
- Authentication and authorization
- Validation and Problem Details
- Database-state verification

Integration tests use `WebApplicationFactory` and SQLiteevelopment SQL Server database.

For coverage details, testing boundaries, SQL Server verification, and Docker Compose verification, see the docs/testing.md.

## API Overview

The API exposes four main groups of endpoints:

- **Products:** public reads and Admin-protected writes
- **Customers:** Admin-protected creation, retrieval, listing, and customer-order queries
- **Orders:** Admin-protected placement, retrieval, listing, and cancellation
- **Health checks:** public liveness and readiness endpoints

The order workflow validates customer and product existence, checks inventory, calculates authoritative totals, reduces stock, creates order-item snapshots, and persists the operation through one unit of work.

Cancellation restores inventory and is idempotent, so repeated cancellation does not restore stock more than once.

For endpoint tables, request examples, query parameters, authorization requirements, response behavior, and the complete manual verification flow, see the docs/api-reference.md.

## Design Overview

OrderManagement separates responsibilities across four projects:

- **Domain** contains entities, state transitions, and business rules.
- **Application** contains use cases, commands, queries, handlers, responses, exceptions, and persistence abstractions.
- **Infrastructure** contains Entity Framework Core persistence, repository implementations, migrations, and SQL Server configuration.
- **API** exposes HTTP endpoints and configures dependency injection, authentication, authorization, error handling, logging, and health checks.

Order placement treats inventory updates, order creation, and order-item persistence as one consistency boundary.

Order items store product-name and unit-price snapshots so historical order details do not change when the current product changes.

For the complete architecture, persistence strategy, transaction boundaries, domain decisions, and API-boundary explanation, see docs/architecture.md.

## Security

The API uses JWT bearer authentication and role-based authorization.

Current access rules are:

- Product reads are public.
- Product writes require the `Admin` role.
- Customer endpoints require the `Admin` role.
- Order endpoints require the `Admin` role.

The current authentication implementation is intentionally learning-oriented and is not a complete production identity platform.

Sensitive development values remain outside committed source code through .NET User Secrets or process-scoped host environment variables.

For authentication behavior, authorization rules, secret handling, database permissions, Data Protection boundaries, and planned security improvements, see the docs/security.md.

## Error Handling

The API uses centralized exception handlers and Problem Details.

Expected HTTP behavior includes:

- `400 Bad Request` for invalid request data
- `401 Unauthorized` when authentication is missing or invalid
- `403 Forbidden` when an authenticated caller lacks the required role
- `404 Not Found` when a customer, product, or order does not exist
- `409 Conflict` when a request conflicts with the current business state

Conflict examples include insufficient inventory and invalid order-status transitions.

## Documentation

Detailed project documentation is available under `docs`:

- docs/api-reference.md
- docs/architecture.md
- docs/docker-compose.md
- docs/local-development.md
- docs/security.md
- docs/testing.md

## Current Limitations

The synchronous Product, Customer, and Order API baseline is implemented, tested, and containerized.

Current limitations include:

- Authentication is learning-oriented rather than a complete production identity system.
- Integration tests use SQLite instead of SQL Server.
- The API does not include concurrency control for simultaneous inventory updates.
- Docker Compose initialization currently applies EF Core migrations from the Windows host.
- Repeatable Git-ignored secret loading has not yet been added.
- Interactive Swagger UI with JWT authorization has not yet been added.
- Persistent and protected Data Protection keys have not yet been configured.
- Continuous integration has not yet been configured.
- Caching has not yet been implemented.
- Messaging and a transactional outbox have not yet been implemented.
- Real-time updates have not yet been implemented.
- Kubernetes and GitOps deployment have not yet been implemented.
- Cloud deployment has not yet been implemented.

These capabilities will be introduced incrementally while preserving the tested synchronous baseline.