# OrderManagement

OrderManagement is a .NET backend learning and portfolio project built around product, customer, inventory, and order-management workflows.

The current implementation demonstrates:

- ASP.NET Core controller-based APIs
- Layered Domain, Application, Infrastructure, and API projects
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
├── sql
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

After configuring `DefaultConnection`, apply the existing migrations from the solution root:

```powershell
dotnet ef database update `
  --project src/OrderManagement.Infrastructure `
  --startup-project src/OrderManagement.Api
```

The database schema includes:

- Products
- Customers
- Orders
- Order items
- Customer-to-order relationships
- Order-to-order-item relationships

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

The current suite contains **122 passing tests**.

The test suite includes:

- Domain unit tests
- Application handler unit tests
- Repository test doubles
- Persistence and transaction integration tests
- HTTP integration tests using `WebApplicationFactory`
- SQLite in-memory persistence for integration tests
- Authentication and authorization scenarios
- Validation and Problem Details scenarios
- Database-state verification after HTTP operations

Integration tests run in the `Testing` environment and do not require the development SQL Server database.

### Product coverage

The tests verify:

- Product creation and persistence
- Product retrieval by ID
- Paginated product listing
- Product search filtering
- Product updates and persisted changes
- Product deletion and persisted removal
- Invalid requests
- Missing products
- Public product reads
- Admin-only product writes
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`

### Customer coverage

The tests verify:

- Customer creation and persistence
- Customer retrieval by ID
- Paginated customer listing
- Customer search by name or email
- Retrieval of orders belonging to a customer
- Customers without orders
- Missing customers
- Invalid requests
- Admin-only access
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`

### Order coverage

The tests verify:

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
- Missing customers, products, and orders
- Insufficient inventory
- Invalid order status transitions
- Admin-only access
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`
- `409 Conflict`

## API Endpoints

### Products

Product reads are public. Product writes require the `Admin` role.

| Method | Endpoint | Description | Access |
|---|---|---|---|
| `GET` | `/api/products` | List products with pagination and optional search | Public |
| `GET` | `/api/products/{id}` | Get a product by ID | Public |
| `POST` | `/api/products` | Create a product | Admin |
| `PUT` | `/api/products/{id}` | Update a product | Admin |
| `DELETE` | `/api/products/{id}` | Delete a product | Admin |

Product-list query parameters:

| Parameter | Default | Description |
|---|---:|---|
| `pageNumber` | `1` | Requested page number; values below 1 are changed to 1 |
| `pageSize` | `10` | Page size clamped to the range 1–100 |
| `search` | None | Optional product-name filter |

### Customers

All Customer endpoints require the `Admin` role.

| Method | Endpoint | Description | Access |
|---|---|---|---|
| `GET` | `/api/customers` | List customers with pagination and optional search | Admin |
| `GET` | `/api/customers/{id}` | Get a customer by ID | Admin |
| `GET` | `/api/customers/{customerId}/orders` | List orders belonging to a customer | Admin |
| `POST` | `/api/customers` | Create a customer | Admin |

Customer-list query parameters:

| Parameter | Default | Description |
|---|---:|---|
| `pageNumber` | `1` | Requested page number; values below 1 are changed to 1 |
| `pageSize` | `10` | Page size clamped to the range 1–100 |
| `search` | None | Optional customer-name or email filter |

The customer-order endpoint also accepts `pageNumber` and `pageSize`.

### Orders

All Order endpoints require the `Admin` role.

| Method | Endpoint | Description | Access |
|---|---|---|---|
| `GET` | `/api/orders` | List orders with pagination | Admin |
| `GET` | `/api/orders/{id}` | Get an order and its item details | Admin |
| `POST` | `/api/orders` | Place an order | Admin |
| `POST` | `/api/orders/{id}/cancel` | Cancel a completed order | Admin |

Order-list query parameters:

| Parameter | Default | Description |
|---|---:|---|
| `pageNumber` | `1` | Requested page number; values below 1 are changed to 1 |
| `pageSize` | `10` | Page size clamped to the range 1–100 |

### Health Checks

| Endpoint | Purpose |
|---|---|
| `/health/live` | Confirms that the API process is running |
| `/health/ready` | Verifies readiness, including SQL Server availability |

## Example Requests

### Create a customer

```http
POST /api/customers
Authorization: Bearer <admin-token>
Content-Type: application/json

{
  "name": "Jane Customer",
  "email": "jane@example.com"
}
```

### Create a product

```http
POST /api/products
Authorization: Bearer <admin-token>
Content-Type: application/json

{
  "name": "Mechanical Keyboard",
  "price": 1499.99,
  "stockQuantity": 10
}
```

### Place an order

```http
POST /api/orders
Authorization: Bearer <admin-token>
Content-Type: application/json

{
  "customerId": "<customer-id>",
  "items": [
    {
      "productId": "<product-id>",
      "quantity": 2
    }
  ]
}
```

The server retrieves the current product name and price, calculates item totals, calculates the order total, reduces inventory, and persists the order in one unit of work.

### Cancel an order

```http
POST /api/orders/<order-id>/cancel
Authorization: Bearer <admin-token>
```

Cancellation changes a completed order to `CANCELLED` and restores the quantities of its products.

Repeated cancellation is idempotent: once an order is cancelled, sending the same request again does not restore stock a second time.

## Authentication and Authorization

The API uses JWT bearer authentication.

Send the token in the HTTP `Authorization` header:

```http
Authorization: Bearer <token>
```

The project contains a small, learning-oriented token implementation for demonstrating authentication, claims, roles, `401 Unauthorized`, and `403 Forbidden`.

This implementation is intentionally limited and is not intended to act as a production identity provider.

Authorization rules:

- Product reads are public.
- Product writes require the `Admin` role.
- Customer endpoints require the `Admin` role.
- Order endpoints require the `Admin` role.

## Design Decisions

### Layered Architecture

The solution separates responsibilities across four projects:

- **Domain** contains entities, state transitions, and business rules.
- **Application** contains use cases, commands, queries, handlers, responses, exceptions, and repository abstractions.
- **Infrastructure** contains EF Core persistence, repository implementations, migrations, and SQL Server configuration.
- **API** exposes HTTP endpoints and configures dependency injection, authentication, authorization, error handling, logging, and health checks.

The Application layer depends on abstractions rather than concrete database implementations. This allows application behavior to be unit tested without SQL Server.

### Feature-Oriented Organization

Application models are grouped by feature:

```text
Application
├── Customers
│   ├── CreateCustomer
│   ├── GetCustomer
│   └── CustomerResponse.cs
├── Orders
│   ├── CancelOrder
│   ├── GetOrder
│   ├── PlaceOrder
│   └── OrderResponse.cs
└── Products
    ├── CreateProduct
    ├── DeleteProduct
    ├── GetProduct
    ├── UpdateProduct
    └── ProductResponse.cs
```

Shared feature response models are kept at the feature root, while operation-specific commands, queries, and handlers remain in their corresponding operation folders.

### Persistence

SQL Server is the primary application database.

Entity Framework Core is used for application persistence and migrations. Direct T-SQL exercises are maintained separately to inspect, understand, and verify database behavior.

Integration tests replace SQL Server with SQLite in-memory persistence. This allows real relational behavior and HTTP workflows to be tested without modifying development data.

SQLite integration tests do not replace SQL Server-specific verification.

### Order Consistency Boundary

Placing an order is treated as one unit of work.

The Place Order handler:

1. Confirms that the customer exists.
2. Loads the requested products.
3. Verifies that every requested product exists.
4. Verifies that sufficient inventory is available.
5. Decreases stock on the tracked product entities.
6. Creates the order and immutable order-item snapshots.
7. Completes the order.
8. Adds the order aggregate to the EF Core context.
9. Calls `IUnitOfWork.SaveChangesAsync` once.

Product stock updates, the order, and its order items are tracked by the same scoped `ApplicationDbContext`.

EF Core persists these changes through one `SaveChangesAsync` call, so the changes commit as one database transaction. If persistence fails, the operation must not leave a partially persisted order or partially updated inventory.

### Order Item Snapshots

Each order item stores:

- Product ID
- Product name at the time of purchase
- Unit price at the time of purchase
- Quantity

Historical order details therefore do not depend on later changes to the current product name or price.

### Order Cancellation

Only completed orders can transition to `CANCELLED`.

A successful cancellation restores the ordered quantities to the corresponding products and persists the order and inventory changes through one unit of work.

Cancellation is idempotent. Cancelling an already cancelled order returns its existing cancelled state without restoring inventory again.

### Database Relationships

The database enforces these relationships:

- Every order references an existing customer.
- A customer cannot be deleted while orders reference it.
- Every order item belongs to an order.
- Deleting an order deletes its order items.

### Pagination

Product, customer, and order list endpoints return:

- `Items`
- `PageNumber`
- `PageSize`
- `TotalCount`
- `TotalPages`
- `HasPreviousPage`
- `HasNextPage`

Page numbers below 1 are normalized to 1. Page sizes are restricted to the range 1–100.

## Error Handling

The API uses centralized exception handlers and Problem Details rather than duplicating exception handling inside controllers.

Expected HTTP behaviors include:

- `400 Bad Request` for invalid request data
- `401 Unauthorized` when authentication is missing or invalid
- `403 Forbidden` when an authenticated caller lacks the required role
- `404 Not Found` when a customer, product, or order does not exist
- `409 Conflict` when a request conflicts with current business state

Conflict examples include:

- Insufficient product stock
- An invalid order status transition

## Security

JWT signing keys and database credentials are kept outside committed development source through User Secrets.

The current security implementation demonstrates:

- JWT token validation
- Role claims
- Policy-based authorization
- Public and protected endpoints
- The difference between `401 Unauthorized` and `403 Forbidden`

It is not a complete user-registration, credential-management, token-renewal, or identity-provider implementation.

## Current Limitations

The synchronous Product, Customer, and Order API baseline is implemented and tested.

Current limitations include:

- Authentication is learning-oriented rather than a complete production identity system.
- Integration tests use SQLite instead of SQL Server.
- The API does not yet include concurrency control for simultaneous inventory updates.
- The application is not yet containerized.
- Continuous integration has not yet been configured.
- Caching has not yet been implemented.
- Messaging and an outbox pattern have not yet been implemented.
- Real-time updates have not yet been implemented.
- Kubernetes and GitOps deployment have not yet been implemented.
- Cloud deployment has not yet been implemented.

These capabilities are intended to be added incrementally while preserving the tested synchronous baseline.
