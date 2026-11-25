# OrderManagement

OrderManagement is a .NET backend learning project built around a product management API.

The current implementation demonstrates:

- ASP.NET Core controller-based APIs
- Clean separation between Domain, Application, Infrastructure, and API layers
- Entity Framework Core with SQL Server
- Product CRUD operations
- Request validation and Problem Details
- Structured logging and health checks
- JWT authentication and role-based authorization
- Unit and HTTP integration testing
- SQLite in-memory databases for integration tests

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
└── OrderManagement.http
```

## Prerequisites

To build and run the project locally, you need:

- .NET 10 SDK
- SQL Server
- EF Core command-line tools (`dotnet-ef`)
- Git

## Local Configuration

The API requires a SQL Server connection string and JWT settings.

Sensitive development configuration is stored with .NET User Secrets rather than committed to source control.

From the `src/OrderManagement.Api` directory, configure:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your SQL Server connection string>"
dotnet user-secrets set "Jwt:Issuer" "OrderManagement.Api"
dotnet user-secrets set "Jwt:Audience" "OrderManagement.Client"
dotnet user-secrets set "Jwt:SigningKey" "<your development signing key>"
dotnet user-secrets set "Jwt:ExpirationMinutes" "60"
```

The JWT signing key must contain at least 32 characters.

Do not commit real connection strings, passwords, or JWT signing keys to the repository.

## Database Setup

The application uses SQL Server through Entity Framework Core.

After configuring `DefaultConnection`, apply the existing migrations:

```powershell
dotnet ef database update --project src/OrderManagement.Infrastructure --startup-project src/OrderManagement.Api
```

## Build and Run

From the solution root, restore dependencies and build the solution:

```powershell
dotnet restore
dotnet build
```

Run the API:

```powershell
dotnet run --project src/OrderManagement.Api
```

The API exposes OpenAPI metadata in the Development environment.

## Testing

Run all unit and integration tests from the solution root:

```powershell
dotnet test
```

The test suite includes:

- Domain and application unit tests
- HTTP integration tests using `WebApplicationFactory`
- SQLite in-memory persistence for integration tests
- Product creation and retrieval scenarios
- Validation and error-response scenarios
- Authentication and role-based authorization scenarios

Integration tests use the `Testing` environment and do not require the development SQL Server database.

The current integration tests verify:

- Valid Admin product creation returns `201 Created`
- Retrieving an existing product returns `200 OK`
- Retrieving a missing product returns `404 Not Found`
- Invalid product input returns `400 Bad Request`
- An unauthenticated write returns `401 Unauthorized`
- An authenticated Customer attempting an Admin-only write returns `403 Forbidden`

## API Endpoints

The Product API is available under `/api/products`.

| Method | Endpoint | Description | Access |
|---|---|---|---|
| `GET` | `/api/products` | List products with pagination and optional filtering | Public |
| `GET` | `/api/products/{id}` | Get a product by ID | Public |
| `POST` | `/api/products` | Create a product | Admin |
| `PUT` | `/api/products/{id}` | Update a product | Admin |
| `DELETE` | `/api/products/{id}` | Delete a product | Admin |

### Health Checks

| Endpoint | Purpose |
|---|---|
| `/health/live` | Confirms the API process is running |
| `/health/ready` | Verifies readiness, including SQL Server availability |

### Authentication and Authorization

Product read operations are public.

Product create, update, and delete operations require an authenticated user with the `Admin` role.

The API uses JWT bearer authentication. Send the token in the HTTP `Authorization` header:

```http
Authorization: Bearer <token>
```

The project includes a small learning-oriented token implementation for demonstrating authentication, claims, roles, `401 Unauthorized`, and `403 Forbidden`.

This authentication implementation is intentionally limited and is not intended to act as a production identity provider.

## Design Decisions

### Layered Architecture

The solution separates responsibilities across four primary projects:

- **Domain** contains business entities and business rules.
- **Application** contains use cases, handlers, repository abstractions, commands, and responses.
- **Infrastructure** contains EF Core persistence and SQL Server-specific implementations.
- **API** exposes HTTP endpoints and configures the application host, dependency injection, authentication, authorization, error handling, and health checks.

The Application layer depends on repository abstractions rather than concrete database implementations. This allows application behavior to be tested independently from SQL Server.

### Persistence

SQL Server is the primary application database.

Entity Framework Core is used for application persistence and migrations. Direct T-SQL exercises are used separately to inspect, understand, and verify database behavior.

Integration tests replace SQL Server with an isolated SQLite in-memory database so HTTP scenarios can be exercised without modifying development data.

### Order consistency boundary

Placing an order is treated as one unit of work. The Place Order handler:

1. Loads the customer and requested products.
2. Decreases stock on the tracked product entities.
3. Creates the order and its order items.
4. Adds the order aggregate to the EF Core context.
5. Calls `IUnitOfWork.SaveChangesAsync` once.

The product stock updates, order, and order items are tracked by the same scoped `ApplicationDbContext`. EF Core persists these changes through one `SaveChangesAsync` call, so they commit as one database transaction. If that save fails, the operation must not leave a partially persisted order or partially updated inventory.

The database also enforces these relationships:

- Every order references an existing customer.
- A customer cannot be deleted while orders reference it.
- Every order item belongs to an order.
- Deleting an order deletes its order items.

### Error Handling

The API uses centralized exception handling and Problem Details rather than duplicating exception handling inside individual controller actions.

Expected HTTP behaviors include:

- `400 Bad Request` for invalid requests
- `401 Unauthorized` when authentication is missing or invalid
- `403 Forbidden` when an authenticated caller lacks the required role
- `404 Not Found` when a requested resource does not exist

### Security

Write operations for products require the `Admin` role, while product read operations remain public.

JWT signing keys and database credentials are kept outside committed development source through User Secrets.



## Current Limitations

The project is intentionally still evolving.

Current limitations include:

- Authentication is a learning-oriented JWT implementation rather than a complete production identity system.
- The domain currently centers on product management; customer and order workflows have not yet been implemented.
- Integration tests use SQLite rather than SQL Server, so they do not prove SQL Server-specific database behavior.
- The application is not yet containerized.
- Continuous integration has not yet been configured.
- Caching, messaging, real-time updates, and Kubernetes deployment have not yet been implemented.

These capabilities are intended to be added incrementally while keeping the existing API stable and tested.