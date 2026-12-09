# Testing

OrderManagement includes unit, persistence integration, and HTTP integration tests for the Domain, Application, Infrastructure, and API layers.

## Run the Test Suite

From the solution root, run:

```powershell
dotnet test
```

The current verified suite contains **122 passing tests**.

Before a checkpoint commit, run:

```powershell
dotnet restore
dotnet build
dotnet test
```

A failing required test is a stop condition and must be resolved before committing the checkpoint.

## Test Projects

The test suite is divided into two projects:

```text
tests/
├── OrderManagement.UnitTests
└── OrderManagement.IntegrationTests
```

### Unit Tests

Unit tests verify business rules and application workflows without requiring a real database or HTTP server.

The unit-test project includes:

- Domain entity tests
- Application handler tests
- Repository test doubles
- Unit-of-work test doubles
- Validation and failure-path tests
- Cancellation-token forwarding tests

### Integration Tests

Integration tests verify persistence and HTTP behavior across multiple application layers.

The integration-test project includes:

- EF Core persistence tests
- Transaction and rollback tests
- ASP.NET Core HTTP integration tests
- Authentication and authorization scenarios
- Validation and Problem Details scenarios
- Database-state verification after HTTP operations

## Integration-Test Environment

HTTP integration tests use `WebApplicationFactory` to create an in-process ASP.NET Core test host.

The integration-test environment replaces the normal SQL Server persistence configuration with SQLite in-memory persistence.

This provides:

- Relational database behavior
- Foreign-key enforcement
- EF Core repository verification
- Complete HTTP workflows
- Test isolation from development data

Integration tests run in the `Testing` environment and do not require the development SQL Server database.

SQLite integration tests do not replace SQL Server-specific verification. Provider-specific behavior must still be verified against SQL Server.

## Product Coverage

Product tests verify:

- Product creation and persistence
- Product retrieval by ID
- Paginated product listing
- Product search filtering
- Product updates and persisted changes
- Product deletion and persisted removal
- Invalid product requests
- Missing products
- Public product reads
- Admin-only product writes

Covered HTTP behavior includes:

- `200 OK`
- `201 Created`
- `204 No Content`
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`

## Customer Coverage

Customer tests verify:

- Customer creation and persistence
- Customer retrieval by ID
- Paginated customer listing
- Customer search by name or email
- Retrieval of orders belonging to a customer
- Customers without orders
- Missing customers
- Invalid customer requests
- Admin-only access

Covered HTTP behavior includes:

- `200 OK`
- `201 Created`
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`

## Order Coverage

Order tests verify:

- Complete order placement through the HTTP endpoint
- Order and order-item persistence
- Product stock reduction
- Transactional rollback when order persistence fails
- Order retrieval with item details
- Paginated order listing
- Customer-specific order listing
- Successful order cancellation
- Product stock restoration after cancellation
- Idempotent repeated cancellation
- Missing customers
- Missing products
- Missing orders
- Insufficient inventory
- Invalid order status transitions
- Admin-only access

Covered HTTP behavior includes:

- `200 OK`
- `201 Created`
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`
- `409 Conflict`

## Domain Tests

Domain tests verify that entities cannot enter invalid states.

Examples include:

- Product name requirements
- Positive product prices
- Valid stock quantities
- Valid customer data
- Positive order-item quantities
- At least one item per order
- Server-calculated item subtotals
- Server-calculated order totals
- Valid order status transitions
- Idempotent cancellation behavior

## Application Handler Tests

Application handler tests verify the coordination of domain objects and repository abstractions.

Examples include:

- Successful product operations
- Successful customer operations
- Successful order placement
- Missing-customer rejection
- Missing-product rejection
- Insufficient-stock rejection
- Stock reduction during order placement
- Order-item snapshot creation
- Order retrieval and pagination
- Order cancellation
- Stock restoration during cancellation
- Cancellation-token forwarding
- One unit-of-work commit for a successful operation

Application tests use fakes rather than concrete EF Core repositories.

## Persistence Tests

Persistence integration tests verify the real EF Core repository and unit-of-work implementations.

They cover:

- Entity mappings
- Product persistence
- Customer persistence
- Order persistence
- Order-item persistence
- Customer-to-order relationships
- Order-to-order-item relationships
- Tracked stock changes
- Database transaction behavior
- Rollback when persistence fails

The tests verify that order creation, order items, and product stock changes share one persistence boundary.

## HTTP Integration Tests

HTTP integration tests exercise the application through its public API boundary.

A test request passes through:

```text
HTTP request
    ↓
ASP.NET Core middleware
    ↓
Authentication and authorization
    ↓
Controller
    ↓
Application handler
    ↓
Repository and unit of work
    ↓
SQLite in-memory database
```

These tests verify more than controller return values. They also inspect resulting database state where appropriate.

Examples include:

- A created product exists in the database
- An updated product contains the persisted changes
- A deleted product no longer exists
- An order and its items are persisted
- Product stock is reduced after order placement
- Product stock is restored after cancellation
- A second cancellation does not restore stock again

## Authentication and Authorization Tests

Security-related tests verify:

- Anonymous access to protected endpoints returns `401 Unauthorized`
- An authenticated caller without the required role returns `403 Forbidden`
- An Admin caller can access protected operations
- Public product reads remain accessible without authentication
- Product writes require the Admin role
- Customer endpoints require the Admin role
- Order endpoints require the Admin role

The tests focus on API behavior rather than implementing a complete identity platform.

## Validation and Error Tests

Validation and error-handling tests verify:

- Invalid request bodies return `400 Bad Request`
- Missing resources return `404 Not Found`
- Business conflicts return `409 Conflict`
- Error responses use Problem Details
- Raw stack traces are not returned to clients
- Unexpected errors pass through centralized exception handling

Conflict scenarios include:

- Insufficient product stock
- Invalid order status transitions

## Transaction and Rollback Verification

Order placement changes several pieces of state:

- Product inventory
- Order data
- Order-item data

These changes must succeed or fail together.

Persistence tests verify that a failed unit-of-work commit does not leave:

- A partially persisted order
- Missing order items
- Partially updated stock

Successful order placement uses one `SaveChangesAsync` call through the unit-of-work abstraction.

## Manual SQL Server Verification

Automated integration tests use SQLite, so important workflows are also verified manually against SQL Server.

The verified workflow includes:

1. Create a customer through HTTP.
2. Create or retrieve a product.
3. Place an order.
4. Retrieve the order.
5. Verify the order-item snapshot.
6. Verify reduced product stock.
7. Verify the persisted customer, order, and order-item rows.
8. Cancel the order.
9. Verify restored product stock.
10. Repeat the cancellation and confirm that stock is not restored twice.

## Docker Compose Verification

The containerized environment is verified separately from the automated test suite.

The verified Docker Compose workflow includes:

- Building the API image
- Starting the API and database services
- Waiting for the database health check
- Applying EF Core migrations to the Compose-managed database
- Calling the API through host port `5050`
- Connecting from the API container to `database:1433`
- Running the complete product, customer, and order workflow
- Removing and recreating the service containers
- Confirming that data remains in the named volume

See the [Docker Compose local-development guide](docker-compose.md) for the complete procedure.

## Test Boundaries

The current test strategy intentionally has these boundaries:

- Unit tests do not require infrastructure.
- HTTP integration tests use SQLite rather than SQL Server.
- SQL Server-specific behavior requires separate verification.
- Docker Compose persistence verification is currently manual.
- The private Postman collection is not yet committed to the repository.
- Postman CLI automation has not yet been added.
- Concurrency behavior for simultaneous inventory updates is not yet covered.
- Caching, messaging, outbox, real-time updates, and deployment workflows are not yet implemented.

These boundaries should remain explicit so the project does not claim coverage it has not demonstrated.